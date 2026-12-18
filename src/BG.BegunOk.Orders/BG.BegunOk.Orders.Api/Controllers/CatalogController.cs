using BG.BegunOk.Orders.Bll;

namespace BG.BegunOk.Orders.Api.Controllers;

public static class CatalogController
{
    public static void MapCatalogController(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/api/catalog", () => Catalog.Products);
}
