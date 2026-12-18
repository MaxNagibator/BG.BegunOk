using System.Text.Json.Serialization;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Складское движение с поставщиком.
/// </summary>
/// <param name="SupplierId">Идентификатор поставщика.</param>
/// <param name="ProductId">Артикул товара.</param>
/// <param name="Quantity">Количество единиц.</param>
/// <param name="Inbound">Признак поступления товара.</param>
/// <param name="At">Время операции в UTC.</param>
public sealed record SupplierMovementResponse(
    [property: JsonPropertyName("supplierId"), JsonRequired] Guid SupplierId,
    [property: JsonPropertyName("productId"), JsonRequired] string ProductId,
    [property: JsonPropertyName("quantity"), JsonRequired] int Quantity,
    [property: JsonPropertyName("inbound"), JsonRequired] bool Inbound,
    [property: JsonPropertyName("at"), JsonRequired] DateTime At);
