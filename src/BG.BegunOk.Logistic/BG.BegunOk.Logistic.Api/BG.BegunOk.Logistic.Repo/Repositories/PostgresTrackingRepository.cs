using BG.BegunOk.Logistic.Repo.Models;
using Npgsql;

namespace BG.BegunOk.Logistic.Repo.Repositories;

/// <summary>
/// Проверяет доступ к доставке и фиксирует выдачу заказа.
/// </summary>
public sealed class PostgresTrackingRepository(NpgsqlDataSource dataSource)
{
    public async Task<TrackingOrder?> FindAsync(Guid customer, Guid order, Guid viewer, string role, CancellationToken ct)
    {
        await using var command = Command("""
            SELECT d.payload->>'Address', CASE WHEN $4 = 'courier' THEN $3 ELSE d.courier_id END,
                d.picked_up_at IS NOT NULL
            FROM public.deliveries d
            WHERE d.customer_id = $1 AND d.order_id = $2 AND (
                ($4 = 'manager' AND d.status IN ('ready', 'assigned')) OR
                ($4 = 'customer' AND d.customer_id = $3 AND d.status = 'assigned') OR
                ($4 = 'courier' AND (d.status = 'ready' OR (d.status = 'assigned' AND d.courier_id = $3))))
            """, customer, order, viewer, role);
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
            return null;

        return new TrackingOrder(reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetGuid(1), reader.GetBoolean(2));
    }

    public async Task<bool> PickUpAsync(Guid customer, Guid order, Guid courier, CancellationToken ct)
    {
        await using var command = Command("""
            UPDATE public.deliveries SET picked_up_at = COALESCE(picked_up_at, now()), last_actor_id = $3
            WHERE customer_id = $1 AND order_id = $2 AND courier_id = $3 AND status = 'assigned'
            """, customer, order, courier);
        return await command.ExecuteNonQueryAsync(ct) == 1;
    }

    private NpgsqlCommand Command(string sql, params object[] values)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var value in values)
            command.Parameters.Add(new NpgsqlParameter { Value = value });
        return command;
    }
}
