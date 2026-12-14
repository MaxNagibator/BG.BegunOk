namespace BG.BegunOk.WareHouse.Bll;

public interface IInventoryRepository
{
    TResult WithInventory<TResult>(Func<Dictionary<string, int>,
        Dictionary<(Guid Customer, Guid Request), Allocation>, WarehouseRecords, TResult> operation);
}

public sealed record WarehouseRecords(Dictionary<string, string> Products,
    Dictionary<Guid, Supplier> Suppliers, List<SupplierMovement> SupplierMovements);

public sealed record Allocation(Dictionary<string, int> Items, DateTimeOffset? ExpiresAt);
