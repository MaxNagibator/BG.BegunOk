using BG.BegunOk.Orders.Bll;

namespace BG.BegunOk.Orders.Api.Dto.Orders;

public sealed record OrderResponse(Guid Id, string Address, OrderItem[] Items, int Total,
    DateTimeOffset CreatedAt, string Status, string PaymentStatus = "paid", string PaymentMethod = "mock")
{
    public static OrderResponse From(Order order) =>
        new(order.Id, order.Address, order.Items, order.Total, order.CreatedAt, order.Status,
            PaymentMethod: order.PaymentMethod);
}
