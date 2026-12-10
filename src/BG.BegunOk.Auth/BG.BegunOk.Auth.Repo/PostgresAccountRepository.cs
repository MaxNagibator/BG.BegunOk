using BG.BegunOk.Auth.Business;
using Dapper;
using Npgsql;

namespace BG.BegunOk.Auth.Repo;

public sealed class PostgresAccountRepository(NpgsqlDataSource dataSource) : IAccountRepository
{
    public async Task CheckReadinessAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            SELECT id FROM public.users LIMIT 0;
            SELECT permission FROM public.employee_permissions LIMIT 0;
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<Account?> FindAsync(string email, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT u.id, u.email, u.password_hash, u.account_type,
                   ARRAY(SELECT permission FROM public.employee_permissions
                         WHERE user_id = u.id ORDER BY permission)
            FROM public.users u
            WHERE u.normalized_email = $1
            """;
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = Normalize(email) });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new Account(reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
            reader.GetString(3), reader.GetFieldValue<string[]>(4));
    }

    public async Task<bool> CreateAsync(Account account, CancellationToken cancellationToken)
    {
        const string insertUser = """
            INSERT INTO public.users (id, email, normalized_email, password_hash, account_type)
            VALUES (@Id, @Email, @NormalizedEmail, @PasswordHash, @AccountType)
            ON CONFLICT (normalized_email) DO NOTHING
            """;
        const string insertPermissions = """
            INSERT INTO public.employee_permissions (user_id, permission)
            SELECT @Id, unnest(@Permissions)
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var inserted = await connection.ExecuteAsync(new CommandDefinition(insertUser,
            new { account.Id, account.Email, NormalizedEmail = Normalize(account.Email), account.PasswordHash, account.AccountType },
            transaction, cancellationToken: cancellationToken));
        if (inserted == 0)
            return false;

        if (account.Permissions.Length > 0)
            await connection.ExecuteAsync(new CommandDefinition(insertPermissions,
                new { account.Id, account.Permissions }, transaction, cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static string Normalize(string email) => email.Trim().ToUpperInvariant();
}
