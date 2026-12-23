using BG.BegunOk.Logistic.Repo.Models;
using BG.BegunOk.Logistic.Repo.Repositories;

namespace BG.BegunOk.Logistic.Bll.Services;

public sealed class DeliveryService(PostgresDeliveryRepository repository)
{
    public Task AcceptAsync(Guid customerId, Guid orderId, DeliveryOrder order, Guid pickerId, CancellationToken cancellationToken)
    {
        return repository.AcceptAsync(customerId, orderId, order, pickerId, cancellationToken);
    }

    public Task<List<Delivery>> GetDeliveriesAsync(CancellationToken cancellationToken)
    {
        return repository.ListAsync(null, null, cancellationToken);
    }

    public Task<List<Delivery>> GetCourierDeliveriesAsync(Guid courierId, CancellationToken cancellationToken)
    {
        return repository.ListForCourierAsync(courierId, cancellationToken);
    }

    /// <summary>
    /// Загружает очередь заказов к сборке.
    /// </summary>
    public Task<List<Delivery>> GetPickingDeliveriesAsync(Guid pickerId, CancellationToken cancellationToken)
    {
        return repository.ListForPickingAsync(pickerId, cancellationToken);
    }

    public Task<bool> ApplyAsync(Guid customerId, Guid orderId, Guid actor, DispatchAction action, CancellationToken ct, Guid? performedBy = null)
    {
        return repository.ApplyAsync(customerId, orderId, actor, action, ct, performedBy);
    }

    public Task<List<DeliveryHistoryEntry>> GetHistoryAsync(Guid customerId, Guid orderId, CancellationToken ct)
    {
        return repository.ListHistoryAsync(customerId, orderId, ct);
    }

    public async Task<Delivery?> GetDeliveryAsync(Guid customerId, Guid orderId, CancellationToken cancellationToken)
    {
        var deliveries = await repository.ListAsync(customerId, orderId, cancellationToken);
        return deliveries.Count == 0 ? null : deliveries[0];
    }
}
