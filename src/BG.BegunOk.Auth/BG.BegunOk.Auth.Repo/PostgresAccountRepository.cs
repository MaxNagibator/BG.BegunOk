using BG.BegunOk.Auth.Business;
using Dapper;
using Npgsql;

namespace BG.BegunOk.Auth.Repo;

public sealed class PostgresAccountRepository(NpgsqlDataSource dataSource) : IAccountRepository
{
    public async Task CheckReadinessAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            SELECT full_name, login, disabled FROM public.users LIMIT 0;
            SELECT permission FROM public.employee_permissions LIMIT 0;
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<Account?> FindAsync(string email, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT u.id, u.email, u.password_hash, u.account_type,
                   ARRAY(SELECT permission FROM public.employee_permissions
                         WHERE user_id = u.id ORDER BY permission), u.full_name, u.login
            FROM public.users u
            WHERE NOT u.disabled AND (u.normalized_email = $1
               OR COALESCE(u.normalized_login, CASE WHEN position('@' in u.normalized_email) = 0 THEN u.normalized_email END) = $1)
            """;
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = Normalize(email) });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new Account(reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
            reader.GetString(3), reader.GetFieldValue<string[]>(4),
            reader.IsDBNull(5) ? null : reader.GetString(5), reader.IsDBNull(6) ? null : reader.GetString(6));
    }

    public async Task<bool> UpdateFullNameAsync(Guid accountId, string fullName, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE public.users SET full_name = @FullName WHERE id = @AccountId AND account_type = 'customer'",
            new { AccountId = accountId, FullName = fullName }, cancellationToken: cancellationToken));
        return updated == 1;
    }

    public async Task<bool> CreateAsync(Account account, CancellationToken cancellationToken)
    {
        const string insertUser = """
            INSERT INTO public.users (id, email, normalized_email, password_hash, account_type, login, normalized_login)
            VALUES (@Id, @Email, @NormalizedEmail, @PasswordHash, @AccountType, @Login, @NormalizedLogin)
            ON CONFLICT DO NOTHING
            """;
        const string insertPermissions = """
            INSERT INTO public.employee_permissions (user_id, permission)
            SELECT @Id, unnest(@Permissions)
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var inserted = await connection.ExecuteAsync(new CommandDefinition(insertUser,
            new { account.Id, account.Email, NormalizedEmail = Normalize(account.Email), account.PasswordHash, account.AccountType,
                account.Login, NormalizedLogin = account.Login is null ? null : Normalize(account.Login) },
            transaction, cancellationToken: cancellationToken));
        if (inserted == 0)
            return false;

        if (account.Permissions.Length > 0)
            await connection.ExecuteAsync(new CommandDefinition(insertPermissions,
                new { account.Id, account.Permissions }, transaction, cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<IEnumerable<EmployeeSummary>> ListEmployeesAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT u.id, u.email, ARRAY(
                SELECT permission FROM public.employee_permissions WHERE user_id = u.id ORDER BY permission
            ) AS permissions, u.login, u.disabled
            FROM public.users u WHERE u.account_type = 'employee' ORDER BY u.email
            """;
        await using var command = dataSource.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var employees = new List<EmployeeSummary>();
        while (await reader.ReadAsync(cancellationToken))
            employees.Add(new EmployeeSummary(reader.GetGuid(0), reader.GetString(1), reader.GetFieldValue<string[]>(2),
                reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetBoolean(4)));

        return employees;
    }

    public async Task<bool> SetEmployeePermissionsAsync(Guid id, string[] permissions, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var employee = await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            SELECT id FROM public.users WHERE id = @Id AND account_type = 'employee' FOR UPDATE
            """, new { Id = id }, transaction, cancellationToken: cancellationToken));
        if (employee is null)
            return false;

        await connection.ExecuteAsync(new CommandDefinition("""
            DELETE FROM public.employee_permissions WHERE user_id = @Id AND permission <> 'staff.manage';
            INSERT INTO public.employee_permissions (user_id, permission) SELECT @Id, unnest(@Permissions);
            """, new { Id = id, Permissions = permissions }, transaction, cancellationToken: cancellationToken));
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public sealed record EmployeeSummary(Guid Id, string Email, string[] Permissions, string? Login, bool Disabled);

    public async Task<bool> SetEmployeeDisabledAsync(Guid id, bool disabled, CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE public.users SET disabled = @Disabled WHERE id = @Id AND account_type = 'employee'",
            new { Id = id, Disabled = disabled }, cancellationToken: ct)) == 1;
    }

    private static string Normalize(string email) => email.Trim().ToUpperInvariant();
}
