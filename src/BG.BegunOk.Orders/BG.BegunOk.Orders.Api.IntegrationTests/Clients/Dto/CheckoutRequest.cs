using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Запрос оформления заказа или резерва.
/// </summary>
/// <param name="RequestId">Ключ запроса для повторных вызовов.</param>
/// <param name="Address">Адрес доставки.</param>
/// <param name="Items">Позиции корзины.</param>
/// <param name="PaymentMethod">Способ тестовой оплаты.</param>
public sealed record CheckoutRequest(
    [property: JsonPropertyName("requestId")] Guid RequestId,
    [property: JsonPropertyName("address")] string? Address,
    [property: JsonPropertyName("items")] CartLineRequest?[]? Items,
    [property: JsonPropertyName("paymentMethod")] string? PaymentMethod);
