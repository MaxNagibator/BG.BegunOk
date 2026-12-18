using System.Text.Json;
using Npgsql;
using BG.BegunOk.Orders.Bll;

namespace BG.BegunOk.Orders.Repo.Repositories;

public sealed class PostgresOrderRepository(NpgsqlDataSource dataSource) : IOrderRepository
{
    public async Task<List<Order>> ListAsync(Guid? customerId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(customerId.HasValue
            ? "select payload from public.orders where customer_id = $1 order by created_at desc"
            : "select payload from public.orders order by created_at desc");
        if (customerId.HasValue)
            command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = customerId.Value });

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var orders = new List<Order>();
        while (await reader.ReadAsync(cancellationToken))
            orders.Add(JsonSerializer.Deserialize<Order>(reader.GetString(0))!);
        return orders;
    }

    public async Task<Order?> FindAsync(Guid customerId, Guid id, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            "select payload from public.orders where customer_id = $1 and id = $2");
        AddKey(command, customerId, id);
        return await command.ExecuteScalarAsync(cancellationToken) is string payload
            ? JsonSerializer.Deserialize<Order>(payload) : null;
    }

    public async Task<bool> TryAddAsync(Order candidate, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            with inserted as (
                insert into public.orders (customer_id, id, payload, created_at)
                values ($1, $2, $3::jsonb, $4)
                on conflict do nothing
                returning customer_id, id, payload
            )
            insert into public.delivery_outbox (customer_id, order_id, payload)
            select customer_id, id, payload from inserted
            """);
        AddKey(command, candidate.CustomerId, candidate.Id);
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = JsonSerializer.Serialize(candidate) });
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset> { TypedValue = candidate.CreatedAt });
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> TryUpdateAsync(Order current, Order updated, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            update public.orders set payload = $3::jsonb
            where customer_id = $1 and id = $2 and payload = $4::jsonb
            """);
        AddKey(command, current.CustomerId, current.Id);
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = JsonSerializer.Serialize(updated) });
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = JsonSerializer.Serialize(current) });
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task CheckHealthAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            select 1 from public.orders where false
            union all select 1 from public.delivery_outbox where false
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddKey(NpgsqlCommand command, Guid customerId, Guid id)
    {
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = customerId });
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = id });
    }
}
