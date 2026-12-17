using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public interface ISupplierRepository
{
    Supplier? FindSupplier(Guid id);
    void CreateSupplier(Supplier supplier);
    bool UpdateSupplier(Supplier supplier);
    bool DeleteSupplier(Guid id);
}
