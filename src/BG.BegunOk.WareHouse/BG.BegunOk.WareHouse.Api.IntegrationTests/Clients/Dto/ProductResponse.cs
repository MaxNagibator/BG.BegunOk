using System.Text.Json.Serialization;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Карточка товара.
/// </summary>
/// <param name="Id">Идентификатор товара.</param>
/// <param name="Article">Уникальный артикул.</param>
/// <param name="Name">Название товара.</param>
public sealed record ProductResponse(
    [property: JsonPropertyName("id"), JsonRequired] Guid Id,
    [property: JsonPropertyName("article"), JsonRequired] string Article,
    [property: JsonPropertyName("name"), JsonRequired] string? Name);
