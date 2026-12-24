using System.Text.Json;
using BG.BegunOk.Logistic.Repo.Models;
using Npgsql;

namespace BG.BegunOk.Logistic.Repo.Repositories;

public sealed class PostgresDeliveryRepository(NpgsqlDataSource dataSource)
{
    private const string Select = """
        SELECT customer_id, order_id, payload, received_at, status, manager_id, courier_id, delivered_at, picker_id, picked_up_at
        FROM public.deliveries
        """;

    public async Task AcceptAsync(Guid customerId, Guid orderId, DeliveryOrder request, Guid pickerId,
        CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            insert into public.deliveries (customer_id, order_id, payload, picker_id)
            values ($1, $2, $3::jsonb, $4) on conflict do nothing
            """);
        AddKey(command, customerId, orderId);
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = JsonSerializer.Serialize(request) });
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = pickerId });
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
    /// Возвращает заказы, которые ещё можно собрать.
    /// </summary>
    public async Task<List<Delivery>> ListForPickingAsync(Guid pickerId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(Select +
            "\nWHERE status IN ('new', 'processing') AND (picker_id IS NULL OR picker_id = $1) ORDER BY received_at, customer_id, order_id");
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = pickerId });
        return await ReadAsync(command, cancellationToken);
    }

    /// <summary>
    /// Проверяет этап и меняет назначение одним атомарным SQL-оператором.
    /// </summary>
    public async Task<bool> ApplyAsync(Guid customerId, Guid orderId, Guid actor, DispatchAction action,
        CancellationToken cancellationToken, Guid? performedBy = null)
    {
        var change = action switch
        {
            DispatchAction.Start => """
                SET last_actor_id = $4, status = 'processing', manager_id = $3 WHERE customer_id = $1 AND order_id = $2
                AND (status = 'new' OR (status = 'processing' AND manager_id = $3))
                """,
            DispatchAction.Ready => """
                SET last_actor_id = $4, status = 'ready' WHERE customer_id = $1 AND order_id = $2
                AND status IN ('processing', 'ready') AND manager_id = $3
                """,
            DispatchAction.Assign or DispatchAction.Claim => """
                SET last_actor_id = $4, status = 'assigned', courier_id = $3 WHERE customer_id = $1 AND order_id = $2
                AND (status = 'ready' OR (status = 'assigned' AND courier_id = $3))
                """,
            DispatchAction.Pick => """
                SET last_actor_id = $4, status = 'ready', picker_id = $3 WHERE customer_id = $1 AND order_id = $2
                AND ((status IN ('new', 'processing') AND (picker_id IS NULL OR picker_id = $3))
                    OR (status = 'ready' AND picker_id = $3))
                """,
            DispatchAction.Complete => """
                SET last_actor_id = $4, status = 'delivered', delivered_at = COALESCE(delivered_at, now())
                WHERE customer_id = $1 AND order_id = $2
                AND status IN ('assigned', 'delivered') AND courier_id = $3
                """,
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        await using var command = dataSource.CreateCommand("UPDATE public.deliveries " + change);
        AddKey(command, customerId, orderId);
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = actor });
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = performedBy ?? actor });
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
                reader.IsDBNull(7) ? null : reader.GetFieldValue<DateTimeOffset>(7), ReadGuid(reader, 8),
                reader.IsDBNull(9) ? null : reader.GetFieldValue<DateTimeOffset>(9)));
        return deliveries;
    }

    /// <summary>
    /// Возвращает журнал заявки в порядке зафиксированных изменений.
    /// </summary>
    public async Task<List<DeliveryHistoryEntry>> ListHistoryAsync(Guid customerId, Guid orderId, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand("""
            SELECT occurred_at, previous_status, status, actor_id, manager_id, picker_id, courier_id, is_imported
            FROM public.delivery_history WHERE customer_id = $1 AND order_id = $2 ORDER BY id
            """);
        AddKey(command, customerId, orderId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var history = new List<DeliveryHistoryEntry>();
        while (await reader.ReadAsync(ct))
            history.Add(new DeliveryHistoryEntry(reader.GetFieldValue<DateTimeOffset>(0),
                reader.IsDBNull(1) ? null : reader.GetString(1), reader.GetString(2),
                ReadGuid(reader, 3), ReadGuid(reader, 4), ReadGuid(reader, 5), ReadGuid(reader, 6), reader.GetBoolean(7)));

        return history;
    }

    private static Guid? ReadGuid(NpgsqlDataReader reader, int index)
    {
        return reader.IsDBNull(index) ? null : reader.GetGuid(index);
    }

    public async Task CheckSchemaAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("select status, manager_id, courier_id, delivered_at, picker_id from public.deliveries where false; select id from public.delivery_history where false");
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddKey(NpgsqlCommand command, Guid customerId, Guid orderId)
    {
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = customerId });
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = orderId });
    }
}
