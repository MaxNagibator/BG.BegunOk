using BG.BegunOk.Orders.Bll.Services;
using BG.BegunOk.Orders.Api.Dto.Orders;
using BG.BegunOk.Orders.Bll.Models;
using BG.BegunOk.Orders.Api.Dto;
using System.Security.Claims;

namespace BG.BegunOk.Orders.Api.Controllers;

public static class CustomerOrdersController
{
    public static void MapCustomerOrdersController(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/orders").RequireAuthorization("customer");
        group.MapGet("", GetOrders);
        group.MapGet("/{id:guid}", GetOrder).Produces<ErrorResponse>(404);
        group.MapPost("", Checkout).Produces<OrderResponse>(201).Produces<OrderResponse>(200)
            .Produces<ErrorResponse>(400).Produces<ErrorResponse>(409).Produces<ErrorResponse>(503);
        group.MapPost("/reserve", Reserve).Produces(204)
            .Produces<ErrorResponse>(400).Produces<ErrorResponse>(409).Produces<ErrorResponse>(503);
    }

    private static async Task<OrderResponse[]> GetOrders(ClaimsPrincipal user, OrderManagementService orders,
        CancellationToken cancellationToken)
    {
        return (await orders.GetOrdersAsync(CustomerId(user), cancellationToken)).Select(OrderResponse.From).ToArray();
    }

    private static async Task<OrderResponse> GetOrder(Guid id, ClaimsPrincipal user, OrderManagementService orders,
        CancellationToken cancellationToken)
    {
        return OrderResponse.From(await orders.GetOrderAsync(CustomerId(user), id, cancellationToken));
    }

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
        var result = await service.AllocateAsync(request.ToCommand(), CustomerId(user), checkout, cancellationToken);
        return result.Outcome switch
        {
            OrderOutcome.Reserved => Results.NoContent(),
            OrderOutcome.Created => Results.Created($"/api/orders/{result.Order!.Id}", OrderResponse.From(result.Order)),
            OrderOutcome.Found => Results.Ok(OrderResponse.From(result.Order!)),
            _ => throw new InvalidOperationException("Unknown order outcome.")
        };
    }

    private static Guid CustomerId(ClaimsPrincipal user)
    {
        return Guid.Parse(user.FindFirstValue("sub")!);
    }
}
