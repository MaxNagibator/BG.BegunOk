using BG.BegunOk.Orders.Api.Dto.Catalog;
using BG.BegunOk.Orders.Bll.Services;

namespace BG.BegunOk.Orders.Api.Controllers;

public static class CatalogController
{
    public static void MapCatalogController(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/catalog", GetProducts);
    }

    private static async Task<ProductResponse[]> GetProducts(CatalogService service, CancellationToken cancellationToken)
    {
        return Array.ConvertAll(await service.GetProductsAsync(cancellationToken), ProductResponse.From);
    }
}
