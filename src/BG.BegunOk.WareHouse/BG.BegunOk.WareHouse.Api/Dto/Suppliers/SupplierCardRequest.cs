using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.WareHouse.Api.Dto.Suppliers;

/// <summary>
/// Запрос на сохранение поставщика.
/// </summary>
/// <param name="Name">Название поставщика.</param>
/// <param name="Contact">Контактные данные.</param>
public sealed record SupplierCardRequest(
    [property: Required, StringLength(160)] string? Name,
    [property: StringLength(200)] string? Contact);
