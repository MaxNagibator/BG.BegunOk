using BG.BegunOk.WareHouse.Bll;

namespace BG.BegunOk.WareHouse.Repo;

public sealed class InMemoryInventoryRepository(Dictionary<string, int> available) : IInventoryRepository
{
    private readonly object gate = new();
    private readonly Dictionary<(Guid Customer, Guid Request), Allocation> allocations = new();

    public TResult WithInventory<TResult>(Func<Dictionary<string, int>,
        Dictionary<(Guid Customer, Guid Request), Allocation>, TResult> operation)
    {
        lock (gate)
        {
            return operation(available, allocations);
        }
    }
}
