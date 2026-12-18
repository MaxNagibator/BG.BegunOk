namespace BG.BegunOk.Orders.Bll.Services;

public sealed class OrderManagementService(IOrderRepository orders)
{
    private static readonly HashSet<string> Statuses = new(StringComparer.Ordinal)
    {
        "accepted", "assembling", "out_for_delivery", "delivered", "cancelled"
    };

    public Task<List<Order>> GetOrdersAsync(Guid? customerId, CancellationToken cancellationToken)
    {
        return orders.ListAsync(customerId, cancellationToken);
    }

    public Task<Order?> GetOrderAsync(Guid customerId, Guid id, CancellationToken cancellationToken)
    {
        return orders.FindAsync(customerId, id, cancellationToken);
    }

    public async Task<OrderOperation> ChangeStatusAsync(Guid customerId, Guid id, string? status,
        CancellationToken cancellationToken)
    {
        if (status is null || !Statuses.Contains(status))
            return new OrderOperation(OrderOutcome.Invalid, Message: "Укажите допустимый статус заказа.");

        var current = await orders.FindAsync(customerId, id, cancellationToken);
        if (current is null)
            return new OrderOperation(OrderOutcome.NotFound);

        var updated = current with { Status = status };
        return await orders.TryUpdateAsync(current, updated, cancellationToken)
            ? new OrderOperation(OrderOutcome.Updated, updated)
            : new OrderOperation(OrderOutcome.Conflict, Message: "Заказ уже изменился. Обновите его и повторите запрос.");
    }
}
