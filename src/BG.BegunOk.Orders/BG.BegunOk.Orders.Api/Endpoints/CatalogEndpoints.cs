using BG.BegunOk.Orders.Bll;

internal static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/api/catalog", () => Catalog.Products);
}
