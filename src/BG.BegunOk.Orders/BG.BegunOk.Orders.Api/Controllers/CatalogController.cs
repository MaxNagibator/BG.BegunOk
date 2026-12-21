using BG.BegunOk.Orders.Api.Dto.Catalog;
using BG.BegunOk.Orders.Bll.Services;

namespace BG.BegunOk.Orders.Api.Controllers;

public static class CatalogController
{
    public static void MapCatalogController(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/catalog", GetProducts);
        endpoints.MapGet("/api/catalog/availability", GetAvailability);
    }

    private static async Task<IResult> GetAvailability(CatalogService service, WarehouseClient warehouse,
        HttpContext context, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        var products = await service.GetProductsAsync(cancellationToken);
        var stock = await warehouse.GetAvailableStockAsync(cancellationToken);
        return Results.Ok(products.ToDictionary(product => product.Id,
            product => stock.GetValueOrDefault(product.Article), StringComparer.Ordinal));
    }

    private static async Task<ProductResponse[]> GetProducts(CatalogService service, CancellationToken cancellationToken)
    {
        return Array.ConvertAll(await service.GetProductsAsync(cancellationToken), ProductResponse.From);
    }
}
