using System.Text.Json;
using BG.BegunOk.Orders.Bll;
using Npgsql;

namespace BG.BegunOk.Orders.Repo.Repositories;

public sealed class PostgresDeliveryOutbox(NpgsqlDataSource dataSource)
{
    public async Task<bool> DispatchAsync(Func<Order, CancellationToken, Task<bool>> deliver,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var select = new NpgsqlCommand("""
            select payload from public.delivery_outbox
            where next_attempt_at <= now()
            order by next_attempt_at, customer_id, order_id
            limit 1 for update skip locked
            """, connection, transaction);
        if (await select.ExecuteScalarAsync(cancellationToken) is not string payload)
            return false;

        var order = JsonSerializer.Deserialize<Order>(payload)!;
        var delivered = await deliver(order, cancellationToken);

        await using var finish = new NpgsqlCommand(delivered
            ? "delete from public.delivery_outbox where customer_id = $1 and order_id = $2"
            : """
              update public.delivery_outbox set next_attempt_at = now() + interval '30 seconds'
              where customer_id = $1 and order_id = $2
              """, connection, transaction);
        finish.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = order.CustomerId });
        finish.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = order.Id });
        await finish.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
