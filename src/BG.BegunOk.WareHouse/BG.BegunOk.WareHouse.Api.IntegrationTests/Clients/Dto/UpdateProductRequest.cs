using System.Text.Json.Serialization;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Изменение названия товара.
/// </summary>
public sealed record UpdateProductRequest(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("name")] string? Name);
