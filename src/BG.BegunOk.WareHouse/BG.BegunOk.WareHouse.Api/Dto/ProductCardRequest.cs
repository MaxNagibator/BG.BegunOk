using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.WareHouse.Api.Dto;

public sealed record ProductCardRequest(
    [property: Required, StringLength(80)] string? Article,
    [property: Required, StringLength(160)] string? Name);
