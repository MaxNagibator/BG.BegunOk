namespace BG.BegunOk.Orders.Bll.Models;

public sealed record CheckoutCommand(Guid RequestId, string? Address, CartLine?[]? Items, string? PaymentMethod);
