using System.Collections.Concurrent;

internal sealed class Orders
{
    private readonly ConcurrentDictionary<(Guid Customer, Guid Request), Order> orders = new();

    public IEnumerable<Order> List() => orders.Values.OrderByDescending(order => order.CreatedAt);

    public Order? Find(Guid customerId, Guid id) => orders.GetValueOrDefault((customerId, id));

    public Order GetOrAdd(Order candidate) => orders.GetOrAdd((candidate.CustomerId, candidate.Id), candidate);

    public bool TryUpdate(Order current, Order updated) =>
        orders.TryUpdate((current.CustomerId, current.Id), updated, current);
}

internal sealed record OrderItem(string ProductId, string Name, int UnitPrice, int Quantity);
internal sealed record Order(Guid Id, Guid CustomerId, string Address, OrderItem[] Items, int Total,
    DateTimeOffset CreatedAt, string Status = "accepted", string PaymentMethod = "mock");
