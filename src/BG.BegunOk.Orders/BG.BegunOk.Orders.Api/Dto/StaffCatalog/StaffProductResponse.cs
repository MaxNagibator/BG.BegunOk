using BG.BegunOk.Orders.Bll.Models;

namespace BG.BegunOk.Orders.Api.Dto.StaffCatalog;

/// <summary>
/// Карточка товара для АРМ сотрудника.
/// </summary>
/// <param name="Id">Идентификатор карточки каталога.</param>
/// <param name="Article">Артикул на складе.</param>
/// <param name="Name">Название товара.</param>
/// <param name="Category">Категория в каталоге.</param>
/// <param name="Size">Фасовка.</param>
/// <param name="Price">Цена за единицу в рублях.</param>
/// <param name="Revision">Текущая версия карточки.</param>
/// <param name="WarehouseSyncPending">Карточка ожидает синхронизации со складом.</param>
public sealed record StaffProductResponse(string Id, string Article, string Name, string Category, string Size,
    int Price, long Revision, bool WarehouseSyncPending)
{
    public static StaffProductResponse From(Product product)
    {
        return new(product.Id, product.Article, product.Name, product.Category, product.Size, product.Price,
            product.Revision, product.WarehouseSyncPending);
    }
}
