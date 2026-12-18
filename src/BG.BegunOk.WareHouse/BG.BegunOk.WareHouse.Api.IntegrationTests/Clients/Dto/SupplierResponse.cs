using System.Text.Json.Serialization;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Карточка поставщика.
/// </summary>
/// <param name="Id">Идентификатор поставщика.</param>
/// <param name="Name">Название поставщика.</param>
/// <param name="Contact">Контактные данные.</param>
public sealed record SupplierResponse(
    [property: JsonPropertyName("id"), JsonRequired] Guid Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("contact"), JsonRequired] string? Contact);
