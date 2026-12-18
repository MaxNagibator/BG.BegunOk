using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Товар покупательского каталога.
/// </summary>
/// <param name="Id">Артикул товара.</param>
/// <param name="Name">Название товара.</param>
/// <param name="Category">Категория каталога.</param>
/// <param name="Size">Фасовка товара.</param>
/// <param name="Price">Цена за единицу.</param>
/// <param name="Icon">Значок товара.</param>
/// <param name="Color">Цвет карточки.</param>
public sealed record ProductResponse(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("category"), JsonRequired] string Category,
    [property: JsonPropertyName("size"), JsonRequired] string Size,
    [property: JsonPropertyName("price"), JsonRequired] int Price,
    [property: JsonPropertyName("icon"), JsonRequired] string Icon,
    [property: JsonPropertyName("color"), JsonRequired] string Color);
