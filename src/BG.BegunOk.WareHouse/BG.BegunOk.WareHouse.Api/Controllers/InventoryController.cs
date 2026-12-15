using BG.BegunOk.WareHouse.Api.Dto;
using BG.BegunOk.WareHouse.Bll;

namespace BG.BegunOk.WareHouse.Api.Controllers;

public static class InventoryController
{
    public static void MapRoutes(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/stock", GetStock);
    }

    private static StockResponse GetStock(InventoryService inventory)
    {
        return StockResponse.ToStockResponse(inventory.Snapshot());
    }
}
