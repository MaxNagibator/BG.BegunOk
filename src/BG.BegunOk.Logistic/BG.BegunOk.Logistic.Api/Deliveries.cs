using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

internal sealed class Deliveries(NpgsqlDataSource dataSource) : IHealthCheck
{
    public async Task AcceptAsync(Guid customerId, Guid orderId, DeliveryRequest request,
        CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            insert into logistic.deliveries (customer_id, order_id, payload)
            values ($1, $2, $3::jsonb) on conflict do nothing
            """);
        AddKey(command, customerId, orderId);
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = JsonSerializer.Serialize(request) });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<List<Delivery>> ListAsync(Guid? customerId, Guid? orderId,
        CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(customerId.HasValue && orderId.HasValue
            ? "select customer_id, order_id, payload, received_at from logistic.deliveries where customer_id = $1 and order_id = $2"
            : "select customer_id, order_id, payload, received_at from logistic.deliveries order by received_at desc");
        if (customerId is { } customer && orderId is { } order)
            AddKey(command, customer, order);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var deliveries = new List<Delivery>();
        while (await reader.ReadAsync(cancellationToken))
            deliveries.Add(new Delivery(reader.GetGuid(0), reader.GetGuid(1),
                JsonSerializer.Deserialize<DeliveryRequest>(reader.GetString(2))!,
                reader.GetFieldValue<DateTimeOffset>(3)));
        return deliveries;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("select 1 from logistic.deliveries where false");
        await command.ExecuteNonQueryAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }

    private static void AddKey(NpgsqlCommand command, Guid customerId, Guid orderId)
    {
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = customerId });
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = orderId });
    }
}

internal sealed record DeliveryItem(string ProductId, string Name, int Quantity);
internal sealed record DeliveryRequest(string Address, DeliveryItem[] Items, DateTimeOffset CreatedAt);
internal sealed record Delivery(Guid CustomerId, Guid OrderId, DeliveryRequest Order, DateTimeOffset ReceivedAt);
