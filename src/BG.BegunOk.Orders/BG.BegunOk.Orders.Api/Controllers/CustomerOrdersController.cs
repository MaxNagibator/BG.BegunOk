using BG.BegunOk.Orders.Bll.Services;
using BG.BegunOk.Orders.Api.Dto.Orders;
using BG.BegunOk.Orders.Bll;
using System.Security.Claims;

namespace BG.BegunOk.Orders.Api.Controllers;

public static class CustomerOrdersController
{
    public static void MapCustomerOrdersController(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/orders").RequireAuthorization("customer");
        group.MapGet("", List);
        group.MapGet("/{id:guid}", Get);
        group.MapPost("", Checkout);
        group.MapPost("/reserve", Reserve);
    }

    private static async Task<OrderResponse[]> List(ClaimsPrincipal user, OrderManagementService orders,
        CancellationToken cancellationToken) =>
        (await orders.GetOrdersAsync(CustomerId(user), cancellationToken)).Select(OrderResponse.From).ToArray();

    private static async Task<IResult> Get(Guid id, ClaimsPrincipal user, OrderManagementService orders,
        CancellationToken cancellationToken) =>
        await orders.GetOrderAsync(CustomerId(user), id, cancellationToken) is { } order
            ? Results.Ok(OrderResponse.From(order)) : Results.NotFound();

    private static Task<IResult> Checkout(CheckoutRequest request, ClaimsPrincipal user, OrderService service,
        CancellationToken cancellationToken)
    {
        return Allocate(request, user, service, checkout: true, cancellationToken);
    }

    private static Task<IResult> Reserve(CheckoutRequest request, ClaimsPrincipal user, OrderService service,
        CancellationToken cancellationToken)
    {
        return Allocate(request, user, service, checkout: false, cancellationToken);
    }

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
