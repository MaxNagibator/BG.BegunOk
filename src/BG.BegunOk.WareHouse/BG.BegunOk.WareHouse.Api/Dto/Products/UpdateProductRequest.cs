using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.WareHouse.Api.Dto.Products;

/// <summary>
/// Запрос на изменение товара.
/// </summary>
/// <param name="Id">Идентификатор товара.</param>
/// <param name="Name">Новое название товара.</param>
public sealed record UpdateProductRequest(Guid Id, [property: Required, StringLength(160)] string? Name);
