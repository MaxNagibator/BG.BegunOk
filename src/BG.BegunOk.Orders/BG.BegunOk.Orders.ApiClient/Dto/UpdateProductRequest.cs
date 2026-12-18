using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.ApiClient.Dto;

/// <summary>
/// Запрос на изменение выбранной версии карточки.
/// </summary>
public sealed record UpdateProductRequest(
    [property: JsonPropertyName("revision")] long Revision,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("size")] string Size,
    [property: JsonPropertyName("price")] int Price);
