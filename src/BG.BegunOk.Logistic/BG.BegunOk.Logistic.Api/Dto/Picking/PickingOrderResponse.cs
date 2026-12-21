using BG.BegunOk.Logistic.Repo.Models;

namespace BG.BegunOk.Logistic.Api.Dto.Picking;

/// <summary>
/// Заказ к сборке с перечнем товаров.
/// </summary>
/// <param name="CustomerId">Часть ключа заявки на доставку.</param>
/// <param name="OrderId">Идентификатор заказа.</param>
/// <param name="Status">Текущий этап обработки.</param>
/// <param name="Items">Товары и количество для сборки.</param>
public sealed record PickingOrderResponse(Guid CustomerId, Guid OrderId, string Status, DeliveryItem[] Items)
{
    public static PickingOrderResponse From(Delivery delivery)
    {
        return new(delivery.CustomerId, delivery.OrderId, delivery.Status, delivery.Order.Items.ToArray());
    }
}
