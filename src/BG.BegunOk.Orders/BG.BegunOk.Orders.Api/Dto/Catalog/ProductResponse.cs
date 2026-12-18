using BG.BegunOk.Orders.Bll.Models;

namespace BG.BegunOk.Orders.Api.Dto.Catalog;

/// <summary>
/// Товар покупательского каталога.
/// </summary>
/// <param name="Id">Идентификатор товара в каталоге.</param>
/// <param name="Name">Название товара.</param>
/// <param name="Category">Категория каталога.</param>
/// <param name="Size">Фасовка товара.</param>
/// <param name="Price">Цена за единицу.</param>
/// <param name="Icon">Значок товара.</param>
/// <param name="Color">Цвет карточки.</param>
public sealed record ProductResponse(string Id, string Name, string Category, string Size, int Price, string Icon, string Color)
{
    public static ProductResponse From(Product product)
    {
        return new ProductResponse(product.Id, product.Name, product.Category, product.Size, product.Price, product.Icon, product.Color);
    }
}
