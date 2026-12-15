using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.WareHouse.Api.Dto;

public sealed record SupplierCardRequest(
    [property: Required, StringLength(160)] string? Name,
    [property: StringLength(200)] string? Contact,
    Guid? Id = null);
