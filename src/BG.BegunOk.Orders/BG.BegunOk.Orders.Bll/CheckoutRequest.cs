namespace BG.BegunOk.Orders.Bll;

public sealed record CheckoutRequest(Guid RequestId, string? Address, CartLine?[]? Items, string? PaymentMethod);
