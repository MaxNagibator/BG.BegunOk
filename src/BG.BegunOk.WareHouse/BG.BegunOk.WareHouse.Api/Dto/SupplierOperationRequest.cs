using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.WareHouse.Api.Dto;

public sealed record SupplierOperationRequest(
    Guid SupplierId,
    [property: Required] string? ProductId,
    [property: Range(1, int.MaxValue)] int Quantity,
    [property: Required, AllowedValues("inbound", "outbound")] string? Direction);
