using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.WareHouse.Api.Dto.CatalogSync;

/// <summary>
/// Версия складской карточки из каталога заказов.
/// </summary>
/// <param name="Article">Уникальный артикул.</param>
/// <param name="Name">Название товара.</param>
/// <param name="Revision">Версия карточки в заказах.</param>
public sealed record SyncProductRequest([property: Required, StringLength(80)] string Article,
    [property: Required, StringLength(160)] string Name, long Revision);
