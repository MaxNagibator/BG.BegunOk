namespace BG.BegunOk.Orders.Bll;

public interface IOrderRepository
{
    Task<List<Order>> ListAsync(Guid? customerId, CancellationToken cancellationToken);
    Task<Order?> FindAsync(Guid customerId, Guid id, CancellationToken cancellationToken);
    Task<bool> TryAddAsync(Order candidate, CancellationToken cancellationToken);
    Task<bool> TryUpdateAsync(Order current, Order updated, CancellationToken cancellationToken);
}
