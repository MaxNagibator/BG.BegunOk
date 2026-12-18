using System.Text.Json.Serialization;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Регистрация движения поставщика.
/// </summary>
public sealed record SupplierMovementRequest(
    [property: JsonPropertyName("supplierId")] Guid SupplierId,
    [property: JsonPropertyName("productId")] string? ProductId,
    [property: JsonPropertyName("quantity")] int Quantity,
    [property: JsonPropertyName("direction")] string? Direction);
