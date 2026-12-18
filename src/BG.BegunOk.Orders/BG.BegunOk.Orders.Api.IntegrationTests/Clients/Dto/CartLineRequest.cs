using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Позиция запроса заказа.
/// </summary>
/// <param name="ProductId">Артикул товара.</param>
/// <param name="Quantity">Количество единиц.</param>
public sealed record CartLineRequest(
    [property: JsonPropertyName("productId")] string? ProductId,
    [property: JsonPropertyName("quantity")] int Quantity);
