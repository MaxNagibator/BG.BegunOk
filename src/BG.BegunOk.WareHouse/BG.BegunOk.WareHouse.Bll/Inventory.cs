namespace BG.BegunOk.WareHouse.Bll;

public sealed class Inventory(IInventoryRepository repository)
{
    public bool Allocate((Guid Customer, Guid Request) key, Dictionary<string, int> items, bool checkout)
    {
        return repository.WithInventory((available, allocations) =>
        {
            var now = DateTimeOffset.UtcNow;
            ReleaseExpired(available, allocations, now);

            if (allocations.TryGetValue(key, out var existing))
            {
                if (existing.Items.Count != items.Count ||
                    items.Any(line => existing.Items.GetValueOrDefault(line.Key) != line.Value))
                    return false;

                if (!checkout && existing.ExpiresAt is null)
                    return false;

                if (checkout)
                    allocations[key] = existing with { ExpiresAt = null };

                return true;
            }

            if (items.Any(line => available.GetValueOrDefault(line.Key) < line.Value))
                return false;

            foreach (var (product, quantity) in items)
                available[product] -= quantity;

            allocations.Add(key, new Allocation(items, checkout ? null : now.AddMinutes(15)));
            return true;
        });
    }

    public InventorySnapshot Snapshot()
    {
        return repository.WithInventory((available, allocations) =>
        {
            ReleaseExpired(available, allocations, DateTimeOffset.UtcNow);
            var balances = available.OrderBy(item => item.Key, StringComparer.Ordinal).Select(item => new StockBalance(
                item.Key, item.Value, Reserved(allocations, item.Key),
                allocations.Values.Where(allocation => allocation.ExpiresAt is null)
                    .Sum(allocation => (long)allocation.Items.GetValueOrDefault(item.Key)))).ToArray();
            var movements = allocations.Select(entry => new StockMovement(
                entry.Key.Customer, entry.Key.Request, entry.Value.Items,
                entry.Value.ExpiresAt is null ? "written_off" : "reserved", entry.Value.ExpiresAt)).ToArray();
            return new InventorySnapshot(balances, movements);
        });
    }

    public bool Receive(string productId, int quantity)
    {
        return repository.WithInventory((available, allocations) =>
        {
            ReleaseExpired(available, allocations, DateTimeOffset.UtcNow);
            if (!available.TryGetValue(productId, out var current) ||
                (long)current + Reserved(allocations, productId) + quantity > int.MaxValue)
                return false;

            available[productId] = current + quantity;
            return true;
        });
    }

    private static long Reserved(
        Dictionary<(Guid Customer, Guid Request), Allocation> allocations, string productId) => allocations.Values.Where(allocation => allocation.ExpiresAt is not null)
        .Sum(allocation => (long)allocation.Items.GetValueOrDefault(productId));

    private static void ReleaseExpired(Dictionary<string, int> available,
        Dictionary<(Guid Customer, Guid Request), Allocation> allocations, DateTimeOffset now)
    {
        foreach (var (expiredKey, expired) in allocations.Where(entry => entry.Value.ExpiresAt <= now).ToArray())
        {
            foreach (var (product, quantity) in expired.Items)
                available[product] += quantity;

            allocations.Remove(expiredKey);
        }
    }
}

public sealed record InventorySnapshot(StockBalance[] Balances, StockMovement[] Movements);
public sealed record StockBalance(string ProductId, int Available, long Reserved, long WrittenOff);
public sealed record StockMovement(Guid CustomerId, Guid RequestId, Dictionary<string, int> Items,
    string Status, DateTimeOffset? ExpiresAt);
