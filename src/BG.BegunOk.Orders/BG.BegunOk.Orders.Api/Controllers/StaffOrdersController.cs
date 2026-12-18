using BG.BegunOk.Orders.Bll.Services;
using BG.BegunOk.Orders.Api.Dto.Orders;
using BG.BegunOk.Orders.Api.Dto.StaffOrders;
using BG.BegunOk.Orders.Bll;

namespace BG.BegunOk.Orders.Api.Controllers;

public static class StaffOrdersController
{
    public static void MapStaffOrdersController(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/staff/orders").RequireAuthorization("orders.manage");
        group.MapGet("", GetOrders);
        group.MapGet("/{customerId:guid}/{id:guid}", Get);
        group.MapPatch("/{customerId:guid}/{id:guid}/status", ChangeStatus);
    }

    private static async Task<StaffOrderResponse[]> GetOrders(OrderManagementService orders,
        CancellationToken cancellationToken)
    {
        return (await orders.GetOrdersAsync(null, cancellationToken)).Select(ToResponse).ToArray();
    }

    private static async Task<IResult> Get(Guid customerId, Guid id, OrderManagementService orders,
        CancellationToken cancellationToken) =>
        await orders.GetOrderAsync(customerId, id, cancellationToken) is { } order ? Results.Ok(ToResponse(order)) : Results.NotFound();

    private static async Task<IResult> ChangeStatus(Guid customerId, Guid id, ChangeOrderStatusRequest request,
        OrderManagementService orders, CancellationToken cancellationToken)
    {
        var result = await orders.ChangeStatusAsync(customerId, id, request.Status, cancellationToken);
        return result.Outcome switch
        {
            OrderOutcome.Invalid => Results.BadRequest(new { message = result.Message }),
            OrderOutcome.NotFound => Results.NotFound(),
            OrderOutcome.Conflict => Results.Conflict(new { message = result.Message }),
            OrderOutcome.Updated => Results.Ok(ToResponse(result.Order!)),
            _ => throw new InvalidOperationException("Unknown order status outcome.")
        };
    }

    private static StaffOrderResponse ToResponse(Order order) => new(order.CustomerId, OrderResponse.From(order));

}
