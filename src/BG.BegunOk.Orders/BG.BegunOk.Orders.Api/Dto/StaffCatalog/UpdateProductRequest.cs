using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.Orders.Api.Dto.StaffCatalog;

/// <summary>
/// Новые данные карточки каталога.
/// </summary>
/// <param name="Revision">Версия открытой сотрудником карточки.</param>
/// <param name="Name">Название товара.</param>
/// <param name="Category">Категория в каталоге.</param>
/// <param name="Size">Фасовка.</param>
/// <param name="Price">Цена за единицу в рублях.</param>
public sealed record UpdateProductRequest(long Revision, [property: Required, StringLength(160)] string Name,
    [property: Required, StringLength(80)] string Category, [property: Required, StringLength(80)] string Size,
    [property: Range(1, 1000000)] int Price);
