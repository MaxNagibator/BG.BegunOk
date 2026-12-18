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

    public async Task<Order> GetOrderAsync(Guid customerId, Guid id, CancellationToken cancellationToken)
    {
        return await orders.FindAsync(customerId, id, cancellationToken)
            ?? throw new BusinessNotFoundException("Заказ не найден.");
    }

    public async Task<Order> ChangeStatusAsync(Guid customerId, Guid id, string? status,
        CancellationToken cancellationToken)
    {
        if (status is null || !Statuses.Contains(status))
            throw new BusinessInvalidInputException("Укажите допустимый статус заказа.");

        var current = await GetOrderAsync(customerId, id, cancellationToken);

        var updated = current with { Status = status };
        if (!await orders.TryUpdateAsync(current, updated, cancellationToken))
            throw new BusinessConflictException("Заказ уже изменился. Обновите его и повторите запрос.");

        return updated;
    }
}
