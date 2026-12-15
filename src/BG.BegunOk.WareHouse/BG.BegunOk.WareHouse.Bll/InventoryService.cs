using BG.BegunOk.WareHouse.Repo;
using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Bll;

public sealed class InventoryService(UnitOfWorkFactory unitOfWorkFactory)
{
    public InventorySnapshot Snapshot()
    {
        using var unitOfWork = unitOfWorkFactory.BeginTransaction();
        unitOfWork.Allocations.ReleaseExpiredAllocations(DateTime.UtcNow);
        var reserved = new Dictionary<string, long>();
        var writtenOff = new Dictionary<string, long>();
        var movements = new List<StockMovement>();
        foreach (var allocation in unitOfWork.Allocations.ListAllocations())
        {
            var isReserved = allocation.ExpiresAt is not null;
            var totals = isReserved ? reserved : writtenOff;
            foreach (var (id, quantity) in allocation.Items)
                totals[id] = totals.GetValueOrDefault(id) + quantity;

            movements.Add(new StockMovement(allocation.CustomerId, allocation.RequestId, allocation.Items,
                isReserved ? "reserved" : "written_off", allocation.ExpiresAt));
        }

        var balances = new SortedDictionary<string, StockBalance>(StringComparer.Ordinal);
        var products = new Dictionary<string, string>();
        foreach (var product in unitOfWork.Products.GetProducts(includeDeleted: true))
        {
            if (!product.IsDeleted)
                balances.Add(product.Article, new StockBalance(product.Article, product.Available,
                    reserved.GetValueOrDefault(product.Article), writtenOff.GetValueOrDefault(product.Article)));
            if (product.Name is not null)
                products.Add(product.Article, product.Name);
        }

        var suppliers = unitOfWork.Suppliers.ListSuppliers().ToArray();
        Array.Sort(suppliers, CompareSuppliers);
        var supplierMovements = unitOfWork.SupplierMovements.ListSupplierMovements().ToArray();
        unitOfWork.Commit();
        return new InventorySnapshot(balances.Values.ToArray(), movements.ToArray(), products, suppliers, supplierMovements);
    }

    private static int CompareSuppliers(Supplier first, Supplier second)
    {
        return StringComparer.CurrentCulture.Compare(first.Name, second.Name);
    }
}
