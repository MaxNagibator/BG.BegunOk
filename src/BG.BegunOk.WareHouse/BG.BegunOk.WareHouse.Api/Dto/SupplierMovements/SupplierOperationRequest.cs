using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.WareHouse.Api.Dto.SupplierMovements;

/// <summary>
/// Запрос на складское движение.
/// </summary>
/// <param name="SupplierId">Идентификатор поставщика.</param>
/// <param name="ProductId">Артикул товара.</param>
/// <param name="Quantity">Положительное количество единиц.</param>
/// <param name="Direction">Направление движения inbound или outbound.</param>
public sealed record SupplierOperationRequest(
    Guid SupplierId,
    [property: Required] string? ProductId,
    [property: Range(1, int.MaxValue)] int Quantity,
    [property: Required, AllowedValues("inbound", "outbound")] string? Direction);
