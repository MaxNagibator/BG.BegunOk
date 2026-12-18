using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Api.Dto.Products;

/// <summary>
/// Карточка товара.
/// </summary>
/// <param name="Id">Идентификатор товара.</param>
/// <param name="Article">Уникальный артикул.</param>
/// <param name="Name">Название товара.</param>
public sealed record ProductResponse(Guid Id, string Article, string? Name)
{
    public static ProductResponse ToProductResponse(Product product)
    {
        return new ProductResponse(product.Id, product.Article, product.Name);
    }
}
