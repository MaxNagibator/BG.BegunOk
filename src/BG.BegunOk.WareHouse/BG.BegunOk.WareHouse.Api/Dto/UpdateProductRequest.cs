using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.WareHouse.Api.Dto;

public sealed record UpdateProductRequest(Guid Id, [property: Required, StringLength(160)] string? Name);
