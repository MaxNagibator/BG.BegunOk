using System.Text.Json.Serialization;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Создание карточки товара.
/// </summary>
public sealed record CreateProductRequest(
    [property: JsonPropertyName("article")] string? Article,
    [property: JsonPropertyName("name")] string? Name);
