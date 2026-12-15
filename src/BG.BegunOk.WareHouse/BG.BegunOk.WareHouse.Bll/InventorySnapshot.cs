using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Bll;

public sealed record InventorySnapshot(StockBalance[] Balances, StockMovement[] Movements,
    Dictionary<string, string> Products, Supplier[] Suppliers, SupplierMovement[] SupplierMovements);
