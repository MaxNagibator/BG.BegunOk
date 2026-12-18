using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.Orders.Api.Dto.StaffCatalog;

/// <summary>
/// Данные новой карточки каталога.
/// </summary>
/// <param name="Article">Уникальный артикул складской карточки.</param>
/// <param name="Name">Название товара.</param>
/// <param name="Category">Категория в каталоге.</param>
/// <param name="Size">Фасовка.</param>
/// <param name="Price">Цена за единицу в рублях.</param>
public sealed record CreateProductRequest([property: Required, StringLength(80)] string Article,
    [property: Required, StringLength(160)] string Name, [property: Required, StringLength(80)] string Category,
    [property: Required, StringLength(80)] string Size, [property: Range(1, 1000000)] int Price);
