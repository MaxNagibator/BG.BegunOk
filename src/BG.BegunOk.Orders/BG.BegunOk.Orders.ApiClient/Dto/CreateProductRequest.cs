using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.ApiClient.Dto;

/// <summary>
/// Запрос на добавление товара в каталог.
/// </summary>
public sealed record CreateProductRequest(
    [property: JsonPropertyName("article")] string Article,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("size")] string Size,
    [property: JsonPropertyName("price")] int Price);
