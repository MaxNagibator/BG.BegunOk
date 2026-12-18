using System.Text.Json.Serialization;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Создание или обновление поставщика.
/// </summary>
public sealed record SupplierRequest(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("contact")] string? Contact);
