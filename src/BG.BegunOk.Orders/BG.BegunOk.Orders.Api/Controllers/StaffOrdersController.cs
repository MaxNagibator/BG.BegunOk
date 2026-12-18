using BG.BegunOk.Orders.Api.Dto;
using BG.BegunOk.Orders.Api.Dto.StaffOrders;
using BG.BegunOk.Orders.Bll.Services;

namespace BG.BegunOk.Orders.Api.Controllers;

public static class StaffOrdersController
{
    public static void MapStaffOrdersController(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/staff/orders").RequireAuthorization("orders.manage");
        group.MapGet("", GetOrders);
        group.MapGet("/{customerId:guid}/{id:guid}", GetOrder).Produces<ErrorResponse>(404);
        group.MapPatch("/{customerId:guid}/{id:guid}/status", ChangeStatus)
            .Produces<ErrorResponse>(400).Produces<ErrorResponse>(404).Produces<ErrorResponse>(409);
    }

    private static async Task<StaffOrderResponse[]> GetOrders(OrderManagementService orders,
        CancellationToken cancellationToken)
    {
        return (await orders.GetOrdersAsync(null, cancellationToken)).Select(StaffOrderResponse.From).ToArray();
    }

    private static async Task<StaffOrderResponse> GetOrder(Guid customerId, Guid id, OrderManagementService orders,
        CancellationToken cancellationToken)
    {
        return StaffOrderResponse.From(await orders.GetOrderAsync(customerId, id, cancellationToken));
    }

    private static async Task<StaffOrderResponse> ChangeStatus(Guid customerId, Guid id, ChangeOrderStatusRequest request,
        OrderManagementService orders, CancellationToken cancellationToken)
    {
        return StaffOrderResponse.From(await orders.ChangeStatusAsync(customerId, id, request.Status, cancellationToken));
    }
}
