namespace BG.BegunOk.Orders.Bll;

public sealed record OrderItem(string ProductId, string Name, int UnitPrice, int Quantity);
public sealed record Order(Guid Id, Guid CustomerId, string Address, OrderItem[] Items, int Total,
    DateTimeOffset CreatedAt, string Status = "accepted", string PaymentMethod = "mock");
