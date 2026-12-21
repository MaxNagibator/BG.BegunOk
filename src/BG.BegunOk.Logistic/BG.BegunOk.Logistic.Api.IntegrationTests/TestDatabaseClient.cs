using System.Text.Json;
using Npgsql;

namespace BG.BegunOk.Logistic.Api.IntegrationTests;

public sealed class TestDatabaseClient(NpgsqlDataSource dataSource)
{
    internal async Task ExecuteAsync(string sql, params object[] values)
    {
        await using var command = dataSource.CreateCommand(sql);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        await command.ExecuteNonQueryAsync();
    }

    public TestDatabaseSeed WithDelivery(Guid userId, out Guid id)
    {
        id = Guid.NewGuid();
        var payload = JsonSerializer.Serialize(new { Address = "Улица Садовая, 15", Items = new[] { new { ProductId = "milk", Name = "Молоко", Quantity = 2 } }, CreatedAt = DateTimeOffset.UtcNow });
        return new TestDatabaseSeed(this, "INSERT INTO public.deliveries (customer_id, order_id, payload, picker_id) VALUES ($1, $2, $3::jsonb, $4)",
            userId, id, payload, CourierDirectoryHandler.PickerId);
    }
}
