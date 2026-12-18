using Npgsql;

namespace BG.BegunOk.Staff.Api.IntegrationTests;

public sealed class TestDatabaseClient(NpgsqlDataSource dataSource)
{
    internal async Task ExecuteAsync(string sql, params object[] values)
    {
        await using var command = dataSource.CreateCommand(sql);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        await command.ExecuteNonQueryAsync();
    }

    public TestDatabaseSeed WithEmployee(Guid id, string email)
    {
        return new TestDatabaseSeed(this, "INSERT INTO public.employees (id, email) VALUES ($1, $2) ON CONFLICT DO NOTHING", id, email);
    }
}
