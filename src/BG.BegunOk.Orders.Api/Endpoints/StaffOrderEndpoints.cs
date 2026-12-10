internal static class StaffOrderEndpoints
{
    private static readonly HashSet<string> Statuses = new(StringComparer.Ordinal)
    {
        "accepted", "assembling", "out_for_delivery", "delivered", "cancelled"
    };

    public static void MapStaffOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/staff/orders").RequireAuthorization("orders.manage");
        group.MapGet("", (Orders orders) => orders.List().Select(ToResponse).ToArray());
        group.MapGet("/{customerId:guid}/{id:guid}", Get);
        group.MapPatch("/{customerId:guid}/{id:guid}/status", ChangeStatus);
    }

    private static IResult Get(Guid customerId, Guid id, Orders orders) =>
        orders.Find(customerId, id) is { } order ? Results.Ok(ToResponse(order)) : Results.NotFound();

    private static IResult ChangeStatus(Guid customerId, Guid id, ChangeStatusRequest request, Orders orders)
    {
        if (request.Status is null || !Statuses.Contains(request.Status))
            return Results.BadRequest(new { message = "Укажите допустимый статус заказа." });

        if (orders.Find(customerId, id) is not { } current)
            return Results.NotFound();

        var updated = current with { Status = request.Status };
        return orders.TryUpdate(current, updated)
            ? Results.Ok(ToResponse(updated))
            : Results.Conflict(new { message = "Заказ уже изменился. Обновите его и повторите запрос." });
    }

    private static StaffOrderResponse ToResponse(Order order) => new(order.CustomerId, OrderResponse.From(order));

    private sealed record StaffOrderResponse(Guid CustomerId, OrderResponse Order);
    private sealed record ChangeStatusRequest(string? Status);
}
