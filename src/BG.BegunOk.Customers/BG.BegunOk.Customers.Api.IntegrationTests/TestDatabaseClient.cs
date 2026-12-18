using Npgsql;

namespace BG.BegunOk.Customers.Api.IntegrationTests;

public sealed class TestDatabaseClient(NpgsqlDataSource dataSource)
{
    internal async Task ExecuteAsync(string sql, params object[] values)
    {
        await using var command = dataSource.CreateCommand(sql);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        await command.ExecuteNonQueryAsync();
    }

    public TestDatabaseSeed WithAddress(Guid userId, string address)
    {
        return new TestDatabaseSeed(this, "INSERT INTO public.delivery_addresses (user_id, address) VALUES ($1, $2)",
            userId, address);
    }
}
