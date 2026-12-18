using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.ApiClient.Dto;

/// <summary>
/// Заказ в представлении сотрудника.
/// </summary>
/// <param name="CustomerId">Идентификатор покупателя.</param>
/// <param name="Order">Данные заказа.</param>
public sealed record StaffOrderResponse(
    [property: JsonPropertyName("customerId"), JsonRequired] Guid CustomerId,
    [property: JsonPropertyName("order"), JsonRequired] OrderResponse Order);
