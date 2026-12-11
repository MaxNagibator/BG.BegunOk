namespace BG.BegunOk.WareHouse.Bll;

public interface IInventoryRepository
{
    TResult WithInventory<TResult>(Func<Dictionary<string, int>,
        Dictionary<(Guid Customer, Guid Request), Allocation>, TResult> operation);
}

public sealed record Allocation(Dictionary<string, int> Items, DateTimeOffset? ExpiresAt);
