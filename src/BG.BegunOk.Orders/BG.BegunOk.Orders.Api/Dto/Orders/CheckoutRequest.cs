using BG.BegunOk.Orders.Bll.Models;

namespace BG.BegunOk.Orders.Api.Dto.Orders;

/// <summary>
/// Запрос оформления заказа или резерва.
/// </summary>
/// <param name="RequestId">Ключ запроса для повторных вызовов.</param>
/// <param name="Address">Адрес доставки.</param>
/// <param name="Items">Позиции корзины.</param>
/// <param name="PaymentMethod">Способ тестовой оплаты.</param>
public sealed record CheckoutRequest(Guid RequestId, string? Address, CartLineRequest?[]? Items, string? PaymentMethod)
{
    public CheckoutCommand ToCommand()
    {
        return new CheckoutCommand(RequestId, Address, Items is null ? null : Array.ConvertAll(Items, ToCartLine), PaymentMethod);
    }

    private static CartLine? ToCartLine(CartLineRequest? item)
    {
        return item is null ? null : new CartLine(item.ProductId, item.Quantity);
    }
}
