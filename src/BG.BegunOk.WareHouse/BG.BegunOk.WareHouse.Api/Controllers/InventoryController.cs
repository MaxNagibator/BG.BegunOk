using BG.BegunOk.WareHouse.Api.Dto.Inventory;
using BG.BegunOk.WareHouse.Bll.Services;
using BG.BegunOk.WareHouse.Api.Dto;
using BG.BegunOk.WareHouse.Bll;

namespace BG.BegunOk.WareHouse.Api.Controllers;

public static class InventoryController
{
    public static void MapRoutes(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/stock", GetStock);
    }

    private static StockBalanceResponse[] GetStock(InventoryService inventory)
    {
        return Array.ConvertAll(inventory.GetBalances(), StockBalanceResponse.ToBalanceResponse);
    }
}
