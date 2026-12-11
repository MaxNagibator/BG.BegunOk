using BG.BegunOk.Orders.Bll;
using System.Security.Claims;

internal static class CustomerOrderEndpoints
{
    public static void MapCustomerOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/orders").RequireAuthorization("customer");
        group.MapGet("", List);
        group.MapGet("/{id:guid}", Get);
        group.MapPost("", (CheckoutRequest request, ClaimsPrincipal user, OrderService service, CancellationToken cancellationToken) =>
            Allocate(request, user, service, checkout: true, cancellationToken));
        group.MapPost("/reserve", (CheckoutRequest request, ClaimsPrincipal user, OrderService service, CancellationToken cancellationToken) =>
            Allocate(request, user, service, checkout: false, cancellationToken));
    }

    private static async Task<OrderResponse[]> List(ClaimsPrincipal user, IOrderRepository orders,
        CancellationToken cancellationToken) =>
        (await orders.ListAsync(CustomerId(user), cancellationToken)).Select(OrderResponse.From).ToArray();

    private static async Task<IResult> Get(Guid id, ClaimsPrincipal user, IOrderRepository orders,
        CancellationToken cancellationToken) =>
        await orders.FindAsync(CustomerId(user), id, cancellationToken) is { } order
            ? Results.Ok(OrderResponse.From(order)) : Results.NotFound();

    private static async Task<IResult> Allocate(CheckoutRequest request, ClaimsPrincipal user, OrderService service,
        bool checkout, CancellationToken cancellationToken)
    {
        var result = await service.AllocateAsync(request, CustomerId(user), checkout, cancellationToken);
        return result.Outcome switch
        {
            OrderOutcome.Invalid => Results.BadRequest(new { message = result.Message }),
            OrderOutcome.Conflict => Results.Conflict(new { message = result.Message }),
            OrderOutcome.WarehouseUnavailable => Results.Json(new { message = result.Message }, statusCode: 503),
            OrderOutcome.Reserved => Results.NoContent(),
            OrderOutcome.Created => Results.Created($"/api/orders/{result.Order!.Id}", OrderResponse.From(result.Order)),
            OrderOutcome.Found => Results.Ok(OrderResponse.From(result.Order!)),
            _ => throw new InvalidOperationException("Unknown order outcome.")
        };
    }

    private static Guid CustomerId(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);
}
