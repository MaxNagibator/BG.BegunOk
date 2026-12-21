using System.Security.Cryptography;
using System.Text;
using BG.BegunOk.WareHouse.Api.Dto.CatalogSync;
using BG.BegunOk.WareHouse.Bll;
using BG.BegunOk.WareHouse.Bll.Services;

namespace BG.BegunOk.WareHouse.Api.Controllers;

/// <summary>
/// Принимает версии карточек от сервиса заказов.
/// </summary>
public static class CatalogSyncController
{
    public static void MapRoutes(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/internal/catalog-availability", GetAvailability).ExcludeFromDescription();
        endpoints.MapPut("/internal/catalog-products", SyncProduct).ExcludeFromDescription();
    }

    private static IResult SyncProduct(SyncProductRequest request, HttpContext context,
        IConfiguration configuration, ProductService products)
    {
        if (!HasCatalogKey(context, configuration))
            return Results.Unauthorized();

        request = request with { Article = request.Article?.Trim()!, Name = request.Name?.Trim()! };
        if (request.Revision <= 0 || !RequestValidation.IsValid(request))
            throw new BusinessInvalidInputException("Укажите артикул, название и версию карточки.");

        products.SyncCatalogProduct(request.Article, request.Name, request.Revision);
        return Results.NoContent();
    }

    private static IResult GetAvailability(HttpContext context, IConfiguration configuration, InventoryService inventory)
    {
        if (!HasCatalogKey(context, configuration))
            return Results.Unauthorized();

        return Results.Ok(inventory.GetBalances().ToDictionary(item => item.ProductId, item => item.Available,
            StringComparer.Ordinal));
    }

    private static bool HasCatalogKey(HttpContext context, IConfiguration configuration)
    {
        var key = configuration["Warehouse:CatalogIngressKey"];
        return !string.IsNullOrEmpty(key) &&
            CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key),
                Encoding.UTF8.GetBytes(context.Request.Headers["X-Catalog-Key"].ToString()));
    }
}
