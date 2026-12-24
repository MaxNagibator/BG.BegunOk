using BG.BegunOk.Logistic.Geo.Api.Models;

using Npgsql;

namespace BG.BegunOk.Logistic.Geo.Api.Repositories;

/// <summary>
/// Хранит геопозиции и подтверждённые координаты адресов в базе Geo.
/// </summary>
public sealed class GeoRepository(NpgsqlDataSource dataSource)
{
    public Task SavePositionAsync(Guid courier, MapPoint point, CancellationToken ct, bool manual)
    {
        // todo postgis включить и хранить по людски
        return WriteAsync("""
            INSERT INTO public.courier_positions (courier_id, latitude, longitude) VALUES ($1, $2, $3)
            ON CONFLICT (courier_id) DO UPDATE SET latitude = EXCLUDED.latitude,
                longitude = EXCLUDED.longitude, updated_at = clock_timestamp()
            WHERE $4 OR courier_positions.updated_at < clock_timestamp() - interval '3 seconds'
            """, ct, courier, point.Latitude, point.Longitude, manual);
    }

    public Task DeletePositionAsync(Guid courier, CancellationToken ct)
    {
        return WriteAsync("DELETE FROM public.courier_positions WHERE courier_id = $1", ct, courier);
    }

    public async Task<CourierPosition?> FindPositionAsync(Guid courier, CancellationToken ct)
    {
        // todo логику с минутами из репы вынести на слой бизнеса
        await using var command = Command("""
            SELECT latitude, longitude, updated_at FROM public.courier_positions
            WHERE courier_id = $1 AND updated_at >= now() - interval '2 minutes'
            """, courier);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new CourierPosition(new(reader.GetDouble(0), reader.GetDouble(1)), reader.GetFieldValue<DateTimeOffset>(2))
            : null;
    }

    public async Task<MapPoint?> FindDestinationAsync(Guid customer, Guid order, CancellationToken ct)
    {
        await using var command = Command("""
            SELECT latitude, longitude FROM public.delivery_destinations WHERE customer_id = $1 AND order_id = $2
            """, customer, order);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? new MapPoint(reader.GetDouble(0), reader.GetDouble(1)) : null;
    }

    public Task SaveDestinationAsync(Guid customer, Guid order, MapPoint point, CancellationToken ct)
    {
        return WriteAsync("""
            INSERT INTO public.delivery_destinations (customer_id, order_id, latitude, longitude)
            VALUES ($1, $2, $3, $4) ON CONFLICT DO NOTHING
            """, ct, customer, order, point.Latitude, point.Longitude);
    }

    public async Task<WarehousePoint?> GetWarehouseAsync(CancellationToken ct)
    {
        await using var command = Command("SELECT name, latitude, longitude FROM public.warehouse WHERE id = 1");
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? new WarehousePoint(reader.GetString(0),
            new MapPoint(reader.GetDouble(1), reader.GetDouble(2))) : null;
    }

    public Task SaveWarehouseAsync(WarehousePoint warehouse, CancellationToken ct)
    {
        return WriteAsync("""
            INSERT INTO public.warehouse (id, name, latitude, longitude) VALUES (1, $1, $2, $3)
            ON CONFLICT (id) DO UPDATE SET name = EXCLUDED.name, latitude = EXCLUDED.latitude,
                longitude = EXCLUDED.longitude
            """, ct, warehouse.Name, warehouse.Point.Latitude, warehouse.Point.Longitude);
    }

    public async Task<bool> RegisterDestinationAsync(Guid customer, Guid order, MapPoint point, CancellationToken ct)
    {
        await SaveDestinationAsync(customer, order, point, ct);
        return await FindDestinationAsync(customer, order, ct) == point;
    }

    public Task CheckAsync(CancellationToken ct)
    {
        return WriteAsync("SELECT 1 FROM public.courier_positions, public.delivery_destinations, public.warehouse WHERE false", ct);
    }

    private async Task WriteAsync(string sql, CancellationToken ct, params object[] values)
    {
        await using var command = Command(sql, values);
        await command.ExecuteNonQueryAsync(ct);
    }

    private NpgsqlCommand Command(string sql, params object[] values)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var value in values)
            command.Parameters.Add(new NpgsqlParameter { Value = value });
        return command;
    }
}
