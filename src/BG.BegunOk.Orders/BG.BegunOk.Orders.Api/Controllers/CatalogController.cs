using BG.BegunOk.Orders.Api.Dto.Catalog;
using BG.BegunOk.Orders.Bll;

namespace BG.BegunOk.Orders.Api.Controllers;

public static class CatalogController
{
    public static void MapCatalogController(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/catalog", GetProducts);
    }

    private static ProductResponse[] GetProducts()
    {
        return Catalog.Products.Select(ProductResponse.From).ToArray();
    }
}
