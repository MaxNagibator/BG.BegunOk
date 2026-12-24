using BG.BegunOk.Logistic.Repo.Models;

namespace BG.BegunOk.Logistic.Api.Dto.Deliveries;

/// <summary>
/// Заявка на доставку в представлении сотрудника.
/// </summary>
/// <param name="CustomerId">Идентификатор покупателя.</param>
/// <param name="OrderId">Идентификатор заказа.</param>
/// <param name="Order">Содержимое заявки.</param>
/// <param name="ReceivedAt">Время получения заявки.</param>
/// <param name="Status">Этап обработки доставки.</param>
/// <param name="ManagerId">Назначенный менеджер.</param>
/// <param name="CourierId">Назначенный курьер.</param>
/// <param name="DeliveredAt">Время завершения доставки.</param>
/// <param name="PickerId">Назначенный сборщик.</param>
/// <param name="ResponsibleId">Сотрудник, который отвечает за заказ на текущем этапе.</param>
/// <param name="ResponsibleRole">Роль ответственного сотрудника.</param>
/// <param name="PickedUpAt">Время получения заказа со склада.</param>
public sealed record DeliveryResponse(Guid CustomerId, Guid OrderId, DeliveryRequest Order, DateTimeOffset ReceivedAt,
    string Status, Guid? ManagerId, Guid? CourierId, DateTimeOffset? DeliveredAt, Guid? PickerId, Guid? ResponsibleId, string? ResponsibleRole, DateTimeOffset? PickedUpAt)
{
    public static DeliveryResponse From(Delivery delivery)
    {
        return new DeliveryResponse(delivery.CustomerId, delivery.OrderId,
            new DeliveryRequest(delivery.Order.Address, delivery.Order.Items, delivery.Order.CreatedAt), delivery.ReceivedAt,
            delivery.Status, delivery.ManagerId, delivery.CourierId, delivery.DeliveredAt, delivery.PickerId, delivery.CourierId ?? delivery.PickerId,
            delivery.CourierId.HasValue ? "courier" : delivery.PickerId.HasValue ? "picker" : null, delivery.PickedUpAt);
    }
}
