using BG.BegunOk.WareHouse.Repo;
using BG.BegunOk.WareHouse.Repo.Models;
using BG.BegunOk.WareHouse.Repo.Repositories;
using Npgsql;

namespace BG.BegunOk.WareHouse.Bll.Services;

public sealed class SupplierService(UnitOfWorkFactory unitOfWorkFactory, NpgsqlDataSource dataSource)
{
    public IReadOnlyList<Supplier> GetSuppliers()
    {
        return PostgresSupplierRepository.GetSuppliers(dataSource);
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

    public void DeleteSupplier(Guid id)
    {
        using var unitOfWork = unitOfWorkFactory.BeginTransaction();
        if (unitOfWork.Suppliers.FindSupplier(id) is null)
            throw new BusinessNotFoundException("Поставщик не найден.");

        if (!unitOfWork.Suppliers.DeleteSupplier(id))
            throw new BusinessConflictException("Поставщика с зарегистрированными движениями удалить нельзя.");

        unitOfWork.Commit();
    }
}
