using System.Text.Json;
using BG.BegunOk.Logistic.Repo.Models;
using Npgsql;

namespace BG.BegunOk.Logistic.Repo.Repositories;

public sealed class PostgresDeliveryRepository(NpgsqlDataSource dataSource)
{
    private const string Select = """
        SELECT customer_id, order_id, payload, received_at, status, manager_id, courier_id, delivered_at
        FROM public.deliveries
        """;

    public async Task AcceptAsync(Guid customerId, Guid orderId, DeliveryOrder request,
        CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            insert into public.deliveries (customer_id, order_id, payload)
            values ($1, $2, $3::jsonb) on conflict do nothing
            """);
        AddKey(command, customerId, orderId);
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = JsonSerializer.Serialize(request) });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<List<Delivery>> ListAsync(Guid? customerId, Guid? orderId,
        CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(Select + (customerId.HasValue && orderId.HasValue
            ? "\nWHERE customer_id = $1 AND order_id = $2"
            : "\nORDER BY received_at DESC, customer_id, order_id"));
        if (customerId is { } customer && orderId is { } order)
            AddKey(command, customer, order);

        return await ReadAsync(command, cancellationToken);
    }

    /// <summary>
    /// Возвращает готовые заявки и доставки текущего курьера.
    /// </summary>
    public async Task<List<Delivery>> ListForCourierAsync(Guid courierId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(Select +
            "\nWHERE status = 'ready' OR courier_id = $1 ORDER BY received_at DESC, customer_id, order_id");
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = courierId });
        return await ReadAsync(command, cancellationToken);
    }

    /// <summary>
    /// Проверяет этап и меняет назначение одним атомарным SQL-оператором.
    /// </summary>
    public async Task<bool> ApplyAsync(Guid customerId, Guid orderId, Guid actor, DispatchAction action,
        CancellationToken cancellationToken)
    {
        var change = action switch
        {
            DispatchAction.Start => """
                SET status = 'processing', manager_id = $3 WHERE customer_id = $1 AND order_id = $2
                AND (status = 'new' OR (status = 'processing' AND manager_id = $3))
                """,
            DispatchAction.Ready => """
                SET status = 'ready' WHERE customer_id = $1 AND order_id = $2
                AND status IN ('processing', 'ready') AND manager_id = $3
                """,
            DispatchAction.Assign or DispatchAction.Claim => """
                SET status = 'assigned', courier_id = $3 WHERE customer_id = $1 AND order_id = $2
                AND (status = 'ready' OR (status = 'assigned' AND courier_id = $3))
                """,
            DispatchAction.Complete => """
                SET status = 'delivered', delivered_at = COALESCE(delivered_at, now())
                WHERE customer_id = $1 AND order_id = $2
                AND status IN ('assigned', 'delivered') AND courier_id = $3
                """,
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        await using var command = dataSource.CreateCommand("UPDATE public.deliveries " + change);
        AddKey(command, customerId, orderId);
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = actor });
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static async Task<List<Delivery>> ReadAsync(NpgsqlCommand command, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var deliveries = new List<Delivery>();
        while (await reader.ReadAsync(cancellationToken))
            deliveries.Add(new Delivery(reader.GetGuid(0), reader.GetGuid(1),
                JsonSerializer.Deserialize<DeliveryOrder>(reader.GetString(2))!,
                reader.GetFieldValue<DateTimeOffset>(3), reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetGuid(5), reader.IsDBNull(6) ? null : reader.GetGuid(6),
                reader.IsDBNull(7) ? null : reader.GetFieldValue<DateTimeOffset>(7)));
        return deliveries;
    }

    public async Task CheckSchemaAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("select status, manager_id, courier_id, delivered_at from public.deliveries where false");
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddKey(NpgsqlCommand command, Guid customerId, Guid orderId)
    {
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = customerId });
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = orderId });
    }
}
