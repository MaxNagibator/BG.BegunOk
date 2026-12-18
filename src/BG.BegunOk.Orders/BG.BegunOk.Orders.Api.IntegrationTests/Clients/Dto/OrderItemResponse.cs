using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Позиция оформленного заказа.
/// </summary>
/// <param name="ProductId">Артикул товара.</param>
/// <param name="Name">Название товара.</param>
/// <param name="UnitPrice">Цена за единицу.</param>
/// <param name="Quantity">Количество единиц.</param>
public sealed record OrderItemResponse(
    [property: JsonPropertyName("productId"), JsonRequired] string ProductId,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("unitPrice"), JsonRequired] int UnitPrice,
    [property: JsonPropertyName("quantity"), JsonRequired] int Quantity);
