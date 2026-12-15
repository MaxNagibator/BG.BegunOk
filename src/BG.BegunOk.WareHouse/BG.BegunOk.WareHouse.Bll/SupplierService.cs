using BG.BegunOk.WareHouse.Repo;
using BG.BegunOk.WareHouse.Repo.Models;
using BG.BegunOk.WareHouse.Repo.Repositories;

namespace BG.BegunOk.WareHouse.Bll;

public sealed class SupplierService(UnitOfWorkFactory unitOfWorkFactory, PostgresSupplierReader reader)
{
    public IReadOnlyList<Supplier> GetSuppliers()
    {
        return reader.GetSuppliers();
    }

    public void RegisterSupplier(string name, string? contact)
    {
        using var unitOfWork = unitOfWorkFactory.BeginTransaction();
        unitOfWork.Suppliers.CreateSupplier(new Supplier(Guid.NewGuid(), name, contact));
        unitOfWork.Commit();
    }

    public void UpdateSupplier(Guid id, string name, string? contact)
    {
        using var unitOfWork = unitOfWorkFactory.BeginTransaction();
        var updated = unitOfWork.Suppliers.UpdateSupplier(new Supplier(id, name, contact));
        unitOfWork.Commit();
        if (!updated)
            throw new BusinessNotFoundException("Поставщик не найден.");
    }
}
