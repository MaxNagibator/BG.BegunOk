using BG.BegunOk.Logistic.Repo.Models;
using BG.BegunOk.Logistic.Repo.Repositories;

namespace BG.BegunOk.Logistic.Bll.Services;

public sealed class DeliveryService(PostgresDeliveryRepository repository)
{
    public Task AcceptAsync(Guid customerId, Guid orderId, DeliveryOrder order, CancellationToken cancellationToken)
    {
        return repository.AcceptAsync(customerId, orderId, order, cancellationToken);
    }

    public Task<List<Delivery>> GetDeliveriesAsync(CancellationToken cancellationToken)
    {
        return repository.ListAsync(null, null, cancellationToken);
    }

    public async Task<Delivery?> GetDeliveryAsync(Guid customerId, Guid orderId, CancellationToken cancellationToken)
    {
        var deliveries = await repository.ListAsync(customerId, orderId, cancellationToken);
        return deliveries.Count == 0 ? null : deliveries[0];
    }
}
