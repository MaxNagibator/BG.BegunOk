using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.WareHouse.Api.Dto.Products;

/// <summary>
/// Запрос на создание товара.
/// </summary>
/// <param name="Article">Уникальный артикул.</param>
/// <param name="Name">Название товара.</param>
public sealed record ProductCardRequest(
    [property: Required, StringLength(80)] string? Article,
    [property: Required, StringLength(160)] string? Name);
