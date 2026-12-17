using BG.BegunOk.WareHouse.Repo;
using BG.BegunOk.WareHouse.Repo.Models;
using BG.BegunOk.WareHouse.Repo.Repositories;

namespace BG.BegunOk.WareHouse.Bll.Services;

public sealed class AllocationService(UnitOfWorkFactory unitOfWorkFactory, PostgresAllocationReader reader)
{
    public IReadOnlyList<Allocation> GetAllocations()
    {
        return reader.GetAllocations();
    }

    public void Allocate((Guid Customer, Guid Request) key, Dictionary<string, int> items, bool checkout)
    {
        using var unitOfWork = unitOfWorkFactory.BeginTransaction();
        var now = DateTime.UtcNow;
        unitOfWork.Allocations.ReleaseExpiredAllocations(now);
        var allocated = TryAllocate(unitOfWork, key, items, checkout, now);
        unitOfWork.Commit();
        if (!allocated)
            throw new BusinessConflictException("Не удалось зарезервировать или списать указанные товары.");
    }

    private static bool TryAllocate(UnitOfWork unitOfWork, (Guid Customer, Guid Request) key,
        Dictionary<string, int> items, bool checkout, DateTime now)
    {
        var existing = unitOfWork.Allocations.FindAllocation(key.Customer, key.Request);
        if (existing is not null)
        {
            if (existing.Items.Count != items.Count || (!checkout && existing.ExpiresAt is null))
                return false;

            foreach (var (id, quantity) in items)
                if (existing.Items.GetValueOrDefault(id) != quantity)
                    return false;

            if (checkout && existing.ExpiresAt is not null)
                unitOfWork.Allocations.CompleteAllocation(key.Customer, key.Request);

            return true;
        }

        var balances = new Dictionary<string, int>();
        foreach (var (id, quantity) in items)
        {
            var product = unitOfWork.Products.FindProduct(id);
            if (product is null || product.Available < quantity)
                return false;

            balances.Add(id, product.Available - quantity);
        }

        foreach (var (id, available) in balances)
            unitOfWork.Products.UpdateAvailable(id, available);

        unitOfWork.Allocations.CreateAllocation(new Allocation(key.Customer, key.Request, checkout ? null : now.AddMinutes(15), items));
        return true;
    }
}
