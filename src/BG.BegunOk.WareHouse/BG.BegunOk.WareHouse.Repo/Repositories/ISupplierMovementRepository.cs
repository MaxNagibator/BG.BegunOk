using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public interface ISupplierMovementRepository
{
    IReadOnlyList<SupplierMovement> ListSupplierMovements();
    void CreateSupplierMovement(SupplierMovement movement);
}
