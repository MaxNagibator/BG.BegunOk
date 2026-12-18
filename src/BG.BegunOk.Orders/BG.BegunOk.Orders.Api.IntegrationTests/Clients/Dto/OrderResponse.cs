using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients.Dto;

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
public sealed record OrderResponse(
    [property: JsonPropertyName("id"), JsonRequired] Guid Id,
    [property: JsonPropertyName("address"), JsonRequired] string Address,
    [property: JsonPropertyName("items"), JsonRequired] OrderItemResponse[] Items,
    [property: JsonPropertyName("total"), JsonRequired] int Total,
    [property: JsonPropertyName("createdAt"), JsonRequired] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("status"), JsonRequired] string Status,
    [property: JsonPropertyName("paymentStatus"), JsonRequired] string PaymentStatus,
    [property: JsonPropertyName("paymentMethod"), JsonRequired] string PaymentMethod);
