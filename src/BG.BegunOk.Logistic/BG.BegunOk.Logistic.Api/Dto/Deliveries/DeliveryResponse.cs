using BG.BegunOk.Logistic.Repo.Models;

namespace BG.BegunOk.Logistic.Api.Dto.Deliveries;

/// <summary>
/// Заявка на доставку в представлении сотрудника.
/// </summary>
/// <param name="CustomerId">Идентификатор покупателя.</param>
/// <param name="OrderId">Идентификатор заказа.</param>
/// <param name="Order">Содержимое заявки.</param>
/// <param name="ReceivedAt">Время получения заявки.</param>
public sealed record DeliveryResponse(Guid CustomerId, Guid OrderId, DeliveryRequest Order, DateTimeOffset ReceivedAt)
{
    public static DeliveryResponse From(Delivery delivery)
    {
        return new DeliveryResponse(delivery.CustomerId, delivery.OrderId,
            new DeliveryRequest(delivery.Order.Address, delivery.Order.Items, delivery.Order.CreatedAt), delivery.ReceivedAt);
    }
}
