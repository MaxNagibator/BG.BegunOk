using BG.BegunOk.Orders.Bll;

namespace BG.BegunOk.Orders.Api.Dto.Orders;

/// <summary>
/// Оформленный заказ покупателя.
/// </summary>
/// <param name="Id">Идентификатор заказа.</param>
/// <param name="Address">Адрес доставки.</param>
/// <param name="Items">Позиции заказа.</param>
/// <param name="Total">Общая стоимость заказа.</param>
/// <param name="CreatedAt">Время оформления.</param>
/// <param name="Status">Статус исполнения.</param>
/// <param name="PaymentStatus">Статус оплаты.</param>
/// <param name="PaymentMethod">Способ оплаты.</param>
public sealed record OrderResponse(Guid Id, string Address, OrderItemResponse[] Items, int Total,
    DateTimeOffset CreatedAt, string Status, string PaymentStatus = "paid", string PaymentMethod = "mock")
{
    public static OrderResponse From(Order order)
    {
        return new OrderResponse(order.Id, order.Address, Array.ConvertAll(order.Items, OrderItemResponse.From),
            order.Total, order.CreatedAt, order.Status, PaymentMethod: order.PaymentMethod);
    }
}
