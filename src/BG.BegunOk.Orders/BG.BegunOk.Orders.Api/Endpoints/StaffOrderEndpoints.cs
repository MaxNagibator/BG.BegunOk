using BG.BegunOk.Orders.Bll;

internal static class StaffOrderEndpoints
{
    private static readonly HashSet<string> Statuses = new(StringComparer.Ordinal)
    {
        "accepted", "assembling", "out_for_delivery", "delivered", "cancelled"
    };

    public static void MapStaffOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/staff/orders").RequireAuthorization("orders.manage");
        group.MapGet("", async (IOrderRepository orders, CancellationToken cancellationToken) =>
            (await orders.ListAsync(null, cancellationToken)).Select(ToResponse).ToArray());
        group.MapGet("/{customerId:guid}/{id:guid}", Get);
        group.MapPatch("/{customerId:guid}/{id:guid}/status", ChangeStatus);
    }

    private static async Task<IResult> Get(Guid customerId, Guid id, IOrderRepository orders,
        CancellationToken cancellationToken) =>
        await orders.FindAsync(customerId, id, cancellationToken) is { } order ? Results.Ok(ToResponse(order)) : Results.NotFound();

    private static async Task<IResult> ChangeStatus(Guid customerId, Guid id, ChangeStatusRequest request,
        IOrderRepository orders, CancellationToken cancellationToken)
    {
        if (request.Status is null || !Statuses.Contains(request.Status))
            return Results.BadRequest(new { message = "Укажите допустимый статус заказа." });

        if (await orders.FindAsync(customerId, id, cancellationToken) is not { } current)
            return Results.NotFound();

        var updated = current with { Status = request.Status };
        return await orders.TryUpdateAsync(current, updated, cancellationToken)
            ? Results.Ok(ToResponse(updated))
            : Results.Conflict(new { message = "Заказ уже изменился. Обновите его и повторите запрос." });
    }

    private static StaffOrderResponse ToResponse(Order order) => new(order.CustomerId, OrderResponse.From(order));

    private sealed record StaffOrderResponse(Guid CustomerId, OrderResponse Order);
    private sealed record ChangeStatusRequest(string? Status);
}
