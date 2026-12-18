using BG.BegunOk.Orders.Api.Dto.Orders;
using BG.BegunOk.Orders.Bll;

namespace BG.BegunOk.Orders.Api.Dto.StaffOrders;

/// <summary>
/// Заказ в представлении сотрудника.
/// </summary>
/// <param name="CustomerId">Идентификатор покупателя.</param>
/// <param name="Order">Данные заказа.</param>
public sealed record StaffOrderResponse(Guid CustomerId, OrderResponse Order)
{
    public static StaffOrderResponse From(Order order)
    {
        return new StaffOrderResponse(order.CustomerId, OrderResponse.From(order));
    }
}
