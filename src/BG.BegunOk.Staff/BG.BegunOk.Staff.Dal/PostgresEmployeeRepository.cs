using BG.BegunOk.Staff.Bll;
using Dapper;
using Npgsql;

namespace BG.BegunOk.Staff.Dal;

public sealed class PostgresEmployeeRepository(NpgsqlDataSource db) : IEmployeeRepository
{
    public async Task<IReadOnlyList<EmployeeCard>> ImportAndListAsync(Employee[] accounts, CancellationToken ct)
    {
        await using var connection = await db.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        foreach (var account in accounts)
            await ImportAsync(connection, account, transaction, ct);

        var cards = await connection.QueryAsync<EmployeeCard>(new CommandDefinition(
            "SELECT id, email, disabled FROM public.employees ORDER BY email", transaction: transaction, cancellationToken: ct));
        await transaction.CommitAsync(ct);
        return cards.AsList();
    }

    public async Task ImportAsync(Employee account, CancellationToken ct)
    {
        await using var connection = await db.OpenConnectionAsync(ct);
        await ImportAsync(connection, account, null, ct);
    }

    public async Task<AuthResult> SetStatusAsync(Guid id, bool disabled, Func<Task<AuthResult>> updateAccount, CancellationToken ct)
    {
        await using var connection = await db.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var found = await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "SELECT id FROM public.employees WHERE id = @Id FOR UPDATE", new { Id = id }, transaction, cancellationToken: ct));
        if (found is null)
            return new AuthResult(404);

        var result = await updateAccount();
        if (!result.Succeeded)
            return result;

        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE public.employees SET disabled = @Disabled WHERE id = @Id",
            new { Id = id, Disabled = disabled }, transaction, cancellationToken: ct));
        await transaction.CommitAsync(ct);
        return new AuthResult(204);
    }

    public async Task CheckReadinessAsync(CancellationToken ct)
    {
        await using var command = db.CreateCommand("SELECT id, email, disabled FROM public.employees LIMIT 0");
        await command.ExecuteNonQueryAsync(ct);
    }

    private static Task ImportAsync(NpgsqlConnection connection, Employee account, NpgsqlTransaction? transaction,
        CancellationToken ct) => connection.ExecuteAsync(new CommandDefinition("""
        INSERT INTO public.employees (id, email, disabled) VALUES (@Id, @Email, @Disabled)
        ON CONFLICT (id) DO NOTHING
        """, account, transaction, cancellationToken: ct));
}
