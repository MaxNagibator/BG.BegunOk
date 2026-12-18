using System.Text.Json;
using Npgsql;

namespace BG.BegunOk.Orders.Api.IntegrationTests;

public sealed class TestDatabaseClient(NpgsqlDataSource dataSource)
{
    internal async Task ExecuteAsync(string sql, params object[] values)
    {
        await using var command = dataSource.CreateCommand(sql);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        await command.ExecuteNonQueryAsync();
    }

    public TestDatabaseSeed WithOrder(Guid userId, out Guid id)
    {
        id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var payload = JsonSerializer.Serialize(new
        {
            Id = id, CustomerId = userId, Address = "Улица Садовая, 15",
            Items = Array.Empty<object>(), Total = 0, CreatedAt = now, Status = "accepted", PaymentMethod = "mock"
        });
        return new TestDatabaseSeed(this, "INSERT INTO public.orders (customer_id, id, payload, created_at) VALUES ($1, $2, $3::jsonb, $4)",
            userId, id, payload, now);
    }
}
