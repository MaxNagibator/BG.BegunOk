using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public interface IAllocationRepository
{
    Allocation? FindAllocation(Guid customerId, Guid requestId);
    IReadOnlyList<Allocation> ListAllocations();
    void CreateAllocation(Allocation allocation);
    void CompleteAllocation(Guid customerId, Guid requestId);
    void ReleaseExpiredAllocations(DateTime now);
    long GetReservedQuantity(string productId);
}
