using BG.BegunOk.WareHouse.Bll;

namespace BG.BegunOk.WareHouse.Api.Dto;

public sealed record StockResponse(StockBalanceResponse[] Balances, StockMovementResponse[] Movements,
    Dictionary<string, string> Products, SupplierResponse[] Suppliers, SupplierMovementResponse[] SupplierMovements)
{
    public static StockResponse ToStockResponse(InventorySnapshot snapshot)
    {
        return new StockResponse(
            Array.ConvertAll(snapshot.Balances, StockBalanceResponse.ToBalanceResponse),
            Array.ConvertAll(snapshot.Movements, StockMovementResponse.ToMovementResponse),
            snapshot.Products,
            Array.ConvertAll(snapshot.Suppliers, SupplierResponse.ToSupplierResponse),
            Array.ConvertAll(snapshot.SupplierMovements, SupplierMovementResponse.ToSupplierMovementResponse));
    }
}
