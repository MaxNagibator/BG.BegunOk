using BG.BegunOk.Orders.Bll;

namespace BG.BegunOk.Orders.Api.Dto.Orders;

/// <summary>
/// Позиция оформленного заказа.
/// </summary>
/// <param name="ProductId">Артикул товара.</param>
/// <param name="Name">Название товара.</param>
/// <param name="UnitPrice">Цена за единицу.</param>
/// <param name="Quantity">Количество единиц.</param>
public sealed record OrderItemResponse(string ProductId, string Name, int UnitPrice, int Quantity)
{
    public static OrderItemResponse From(OrderItem item)
    {
        return new OrderItemResponse(item.ProductId, item.Name, item.UnitPrice, item.Quantity);
    }
}
