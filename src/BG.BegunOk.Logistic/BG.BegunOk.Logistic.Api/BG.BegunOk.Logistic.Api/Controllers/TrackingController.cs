using System.Security.Claims;
using BG.BegunOk.Logistic.Repo.Models;
using BG.BegunOk.Logistic.Repo.Repositories;

namespace BG.BegunOk.Logistic.Api.Controllers;

/// <summary>
/// Принимает координаты и отдаёт маршрут только участникам доставки.
/// </summary>
public static class TrackingController
{
    public static void MapRoutes(IEndpointRouteBuilder endpoints)
    {
        var courier = endpoints.MapGroup("/api/logistic/courier").RequireAuthorization("logistic.courier");
        courier.MapPut("/position", PutPositionAsync);
        courier.MapDelete("/position", DeletePositionAsync);
        courier.MapPut("/{customerId:guid}/{orderId:guid}/pickup", PickUpAsync);
        courier.MapGet("/{customerId:guid}/{orderId:guid}/tracking", GetCourierAsync);
        endpoints.MapGet("/api/logistic/dispatch/{customerId:guid}/{orderId:guid}/tracking", GetManagerAsync)
            .RequireAuthorization("logistic.manage");
        var customer = endpoints.MapGroup("/api/logistic/customer").RequireAuthorization(policy =>
            policy.RequireClaim("account_type", "customer")
                .RequireAssertion(context => Guid.TryParse(context.User.FindFirstValue("sub"), out var id) && id != Guid.Empty));
        customer.MapGet("/{orderId:guid}/tracking", GetCustomerAsync);
        customer.MapGet("/{orderId:guid}/summary", GetCustomerSummaryAsync);
        customer.MapPut("/{orderId:guid}/destination", RegisterDestinationAsync);
        customer.MapGet("/addresses", SearchAddressesAsync);
        customer.MapGet("/warehouse", GetWarehouseAsync);
        var manager = endpoints.MapGroup("/api/logistic/dispatch").RequireAuthorization("logistic.manage");
        manager.MapGet("/warehouse", GetWarehouseAsync);
        manager.MapPut("/warehouse", SaveWarehouseAsync);
    }

    private static Task<IResult> RegisterDestinationAsync(Guid orderId, MapPoint point, ClaimsPrincipal user, GeoClient geo, CancellationToken ct)
    {
        return orderId != Guid.Empty && point.IsValid()
            ? geo.RegisterDestinationAsync(Actor(user), orderId, point, ct)
            : Task.FromResult(Results.BadRequest());
    }

    private static Task<IResult> SearchAddressesAsync(string? q, GeoClient geo, CancellationToken ct)
    {
        var query = q?.Trim();
        return query is { Length: >= 3 and <= 120 }
            ? geo.SearchAddressesAsync(query, ct)
            : Task.FromResult(Results.BadRequest());
    }

    private static Task<IResult> GetWarehouseAsync(GeoClient geo, CancellationToken ct)
    {
        return geo.GetWarehouseAsync(ct);
    }

    private static Task<IResult> SaveWarehouseAsync(BG.BegunOk.Logistic.Api.Dto.Tracking.WarehouseRequest warehouse,
        GeoClient geo, CancellationToken ct)
    {
        return geo.SaveWarehouseAsync(warehouse, ct);
    }

    private static async Task<IResult> PutPositionAsync(MapPoint point, bool? manual, ClaimsPrincipal user, GeoClient geo, CancellationToken ct)
    {
        if (!point.IsValid())
            return Results.BadRequest();

        return await geo.SavePositionAsync(Actor(user), point, ct, manual == true);
    }

    private static async Task<IResult> DeletePositionAsync(ClaimsPrincipal user, GeoClient geo, CancellationToken ct)
    {
        return await geo.DeletePositionAsync(Actor(user), ct);
    }

    private static async Task<IResult> PickUpAsync(Guid customerId, Guid orderId, ClaimsPrincipal user, PostgresTrackingRepository store, CancellationToken ct)
    {
        return await store.PickUpAsync(customerId, orderId, Actor(user), ct)
            ? Results.NoContent() : Results.Conflict();
    }

    private static Task<IResult> GetCourierAsync(Guid customerId, Guid orderId, ClaimsPrincipal user, HttpContext context,
        PostgresTrackingRepository store, GeoClient geo, CancellationToken ct)
    {
        return TrackAsync(customerId, orderId, Actor(user), "courier", context, store, geo, ct);
    }

    private static Task<IResult> GetManagerAsync(Guid customerId, Guid orderId, ClaimsPrincipal user, HttpContext context,
        PostgresTrackingRepository store, GeoClient geo, CancellationToken ct)
    {
        return TrackAsync(customerId, orderId, Actor(user), "manager", context, store, geo, ct);
    }

    private static Task<IResult> GetCustomerAsync(Guid orderId, ClaimsPrincipal user, HttpContext context,
        PostgresTrackingRepository store, GeoClient geo, CancellationToken ct)
    {
        var customer = Actor(user);
        return TrackAsync(customer, orderId, customer, "customer", context, store, geo, ct);
    }

    private static async Task<IResult> GetCustomerSummaryAsync(Guid orderId, ClaimsPrincipal user, HttpContext context,
        BG.BegunOk.Logistic.Bll.Services.DeliveryService deliveries, GeoClient geo, CancellationToken ct)
    {
        context.Response.Headers.CacheControl = "no-store";
        var customer = Actor(user);
        var delivery = await deliveries.GetDeliveryAsync(customer, orderId, ct);
        if (delivery is null)
            return Results.NotFound();
        if (delivery.Status == "assigned")
            return await geo.RouteAsync(customer, orderId,
                new TrackingOrder(delivery.Order.Address, delivery.CourierId, delivery.PickedUpAt.HasValue),
                ct, customerView: true, summaryOnly: true);

        var status = delivery.Status switch
        {
            "processing" => "assembling",
            "ready" => "ready",
            "delivered" => "delivered",
            _ => "accepted"
        };
        return Results.Ok(new { Status = status });
    }

    private static async Task<IResult> TrackAsync(Guid customer, Guid order, Guid viewer, string role, HttpContext context,
        PostgresTrackingRepository store, GeoClient geo, CancellationToken ct)
    {
        context.Response.Headers.CacheControl = "no-store";
        var delivery = await store.FindAsync(customer, order, viewer, role, ct);
        if (delivery is null)
            return Results.NotFound();

        return await geo.RouteAsync(customer, order, delivery, ct, customerView: role == "customer");
    }

    private static Guid Actor(ClaimsPrincipal user)
    {
        return Guid.Parse(user.FindFirstValue("sub")!);
    }
}
