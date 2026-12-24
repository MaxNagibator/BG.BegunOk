using BG.BegunOk.Logistic.Geo.Api.Clients;
using BG.BegunOk.Logistic.Geo.Api.Repositories;
using BG.BegunOk.Logistic.Geo.Api.Models;
using BG.BegunOk.Logistic.Geo.Api.Dto;

using System.Globalization;

namespace BG.BegunOk.Logistic.Geo.Api.Controllers;

/// <summary>
/// Принимает координаты и строит маршруты для логистики.
/// </summary>
public static class GeoEndpoints
{
    public static async Task<IResult> SavePositionAsync(Guid courierId, MapPoint point, bool? manual, GeoRepository store, CancellationToken ct)
    {
        if (courierId == Guid.Empty || !point.IsValid())
            return Results.BadRequest();

        await store.SavePositionAsync(courierId, point, ct, manual == true);
        return Results.NoContent();
    }

    public static async Task<IResult> DeletePositionAsync(Guid courierId, GeoRepository store, CancellationToken ct)
    {
        await store.DeletePositionAsync(courierId, ct);
        return Results.NoContent();
    }

    public static async Task<IResult> RegisterDestinationAsync(Guid customerId, Guid orderId, MapPoint point,
        GeoRepository store, CancellationToken ct)
    {
        if (customerId == Guid.Empty || orderId == Guid.Empty || !point.IsValid())
            return Results.BadRequest();

        return await store.RegisterDestinationAsync(customerId, orderId, point, ct)
            ? Results.NoContent() : Results.Conflict();
    }

    public static async Task<IResult> GetWarehouseAsync(GeoRepository store, IConfiguration settings, CancellationToken ct)
    {
        var warehouse = await store.GetWarehouseAsync(ct);
        if (warehouse is null && Pickup(settings) is { } configured)
            warehouse = new WarehousePoint("Склад", configured);
        return Results.Ok(new
        {
            Warehouse = warehouse,
            MapProviders = new
            {
                Yandex = settings["Maps:YandexBrowserKey"],
                TwoGis = settings["Maps:TwoGisBrowserKey"]
            }
        });
    }

    public static async Task<IResult> SearchAddressesAsync(string? q, RouteProvider provider, CancellationToken ct)
    {
        var query = q?.Trim();
        if (query is not { Length: >= 3 and <= 120 })
            return Results.BadRequest();

        try
        {
            var results = await provider.SearchAddressesAsync(query, ct);
            return results.HasValue ? Results.Json(results.Value) : Results.StatusCode(503);
        }
        catch (Exception error) when (!ct.IsCancellationRequested &&
            error is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException)
        {
            return Results.StatusCode(503);
        }
    }

    public static async Task<IResult> SaveWarehouseAsync(WarehousePoint warehouse, GeoRepository store, CancellationToken ct)
    {
        var name = warehouse.Name?.Trim();
        if (name is not { Length: > 0 and <= 120 } || warehouse.Point is null || !warehouse.Point.IsValid())
            return Results.BadRequest();

        await store.SaveWarehouseAsync(warehouse with { Name = name }, ct);
        return Results.NoContent();
    }

    public static async Task<IResult> GetRouteAsync(GeoRouteRequest delivery, GeoRepository store, RouteProvider provider,
        IConfiguration settings, CancellationToken ct)
    {
        var pickup = (await store.GetWarehouseAsync(ct))?.Point ?? Pickup(settings);
        var destination = await store.FindDestinationAsync(delivery.CustomerId, delivery.OrderId, ct);
        var position = delivery.CourierId is { } courierId ? await store.FindPositionAsync(courierId, ct) : null;
        var courier = position?.Point;
        MapPoint[] track = [];
        RouteLegResponse[] legs = [];
        string? message = null;
        try
        {
            if (destination is null && (destination = await provider.GeocodeAsync(delivery.Address, ct)) is not null)
                await store.SaveDestinationAsync(delivery.CustomerId, delivery.OrderId, destination, ct);

            if (destination is null || pickup is null)
                message = "Не удалось определить точку выдачи или адрес доставки.";
            else if (delivery.PickedUp && courier is { } current)
                (track, legs) = await provider.RouteAsync([current, destination], ["delivery"], ct);
            else if (!delivery.PickedUp && courier is { } start)
                (track, legs) = await provider.RouteAsync([start, pickup, destination], ["pickup", "delivery"], ct);
            else if (!delivery.PickedUp)
                (track, legs) = await provider.RouteAsync([pickup, destination], ["delivery"], ct);
        }
        catch (Exception error) when (!ct.IsCancellationRequested &&
            error is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException or KeyNotFoundException)
        {
            message = "Сервис карт временно недоступен.";
        }

        if (legs.Length == 0)
            message ??= "Пеший маршрут пока недоступен.";
        var eta = courier is not null && legs.Length > 0
            ? (DateTimeOffset?)DateTimeOffset.UtcNow.AddSeconds(legs.Sum(leg => leg.Seconds)) : null;
        if (delivery.SummaryOnly)
            return Results.Ok(new { Status = delivery.PickedUp ? "out_for_delivery" : "courier_assigned", EstimatedArrival = eta });

        if (delivery.CustomerView)
        {
            pickup = null;
            if (!delivery.PickedUp)
            {
                track = [];
                legs = [];
            }
        }

        return Results.Ok(new TrackingResponse(pickup, destination, courier, position?.UpdatedAt, track, legs, eta, message));
    }

    private static MapPoint? Pickup(IConfiguration settings)
    {
        if (!double.TryParse(settings["Maps:PickupLatitude"], CultureInfo.InvariantCulture, out var latitude) ||
            !double.TryParse(settings["Maps:PickupLongitude"], CultureInfo.InvariantCulture, out var longitude))
            return null;

        var point = new MapPoint(latitude, longitude);
        return point.IsValid() ? point : null;
    }

}
