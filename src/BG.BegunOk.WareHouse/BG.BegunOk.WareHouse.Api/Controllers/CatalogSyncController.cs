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
        endpoints.MapPut("/internal/catalog-products", SyncProduct).ExcludeFromDescription();
    }

    private static IResult SyncProduct(SyncProductRequest request, HttpContext context,
        IConfiguration configuration, ProductService products)
    {
        var key = configuration["Warehouse:CatalogIngressKey"];
        if (string.IsNullOrEmpty(key) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key),
                Encoding.UTF8.GetBytes(context.Request.Headers["X-Catalog-Key"].ToString())))
            return Results.Unauthorized();

        request = request with { Article = request.Article?.Trim()!, Name = request.Name?.Trim()! };
        if (request.Revision <= 0 || !RequestValidation.IsValid(request))
            throw new BusinessInvalidInputException("Укажите артикул, название и версию карточки.");

        products.SyncCatalogProduct(request.Article, request.Name, request.Revision);
        return Results.NoContent();
    }
}
