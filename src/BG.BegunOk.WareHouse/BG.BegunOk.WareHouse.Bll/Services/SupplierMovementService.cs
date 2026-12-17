using BG.BegunOk.WareHouse.Repo;
using BG.BegunOk.WareHouse.Repo.Models;
using BG.BegunOk.WareHouse.Repo.Repositories;

namespace BG.BegunOk.WareHouse.Bll.Services;

public sealed class SupplierMovementService(UnitOfWorkFactory unitOfWorkFactory, PostgresSupplierMovementReader reader)
{
    public IReadOnlyList<SupplierMovement> GetSupplierMovements()
    {
        return reader.GetSupplierMovements();
    }

    public void MoveStock(Guid supplierId, string productId, int quantity, bool inbound)
    {
        using var unitOfWork = unitOfWorkFactory.BeginTransaction();
        var now = DateTime.UtcNow;
        unitOfWork.Allocations.ReleaseExpiredAllocations(now);
        var moved = TryMoveStock(unitOfWork, supplierId, productId, quantity, inbound, now);
        unitOfWork.Commit();
        if (!moved)
            throw new BusinessConflictException("Проверьте товар, поставщика и доступный остаток.");
    }

    private static bool TryMoveStock(UnitOfWork unitOfWork, Guid supplierId, string productId,
        int quantity, bool inbound, DateTime now)
    {
        var product = unitOfWork.Products.FindProduct(productId);
        if (product is null || unitOfWork.Suppliers.FindSupplier(supplierId) is null)
            return false;

        if (inbound
            ? (long)product.Available + unitOfWork.Allocations.GetReservedQuantity(productId) + quantity > int.MaxValue
            : product.Available < quantity)
            return false;

        unitOfWork.Products.UpdateAvailable(productId, inbound ? product.Available + quantity : product.Available - quantity);
        unitOfWork.SupplierMovements.CreateSupplierMovement(new SupplierMovement(supplierId, productId, quantity, inbound, now));
        return true;
    }
}
