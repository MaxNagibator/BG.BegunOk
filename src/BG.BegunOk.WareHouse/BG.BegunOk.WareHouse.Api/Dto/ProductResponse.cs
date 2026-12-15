using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Api.Dto;

public sealed record ProductResponse(Guid Id, string Article, string? Name)
{
    public static ProductResponse ToProductResponse(Product product)
    {
        return new ProductResponse(product.Id, product.Article, product.Name);
    }
}
