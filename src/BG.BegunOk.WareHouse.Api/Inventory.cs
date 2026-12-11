internal sealed class Inventory(Dictionary<string, int> available)
{
    private readonly object gate = new();
    private readonly Dictionary<(Guid Customer, Guid Request), Allocation> allocations = new();

    public bool Allocate((Guid Customer, Guid Request) key, Dictionary<string, int> items, bool checkout)
    {
        lock (gate)
        {
            var now = DateTimeOffset.UtcNow;
            ReleaseExpired(now);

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
        }
    }

    public object Snapshot()
    {
        lock (gate)
        {
            ReleaseExpired(DateTimeOffset.UtcNow);
            var balances = available.OrderBy(item => item.Key, StringComparer.Ordinal).Select(item => new
            {
                productId = item.Key, available = item.Value,
                reserved = Reserved(item.Key),
                writtenOff = allocations.Values.Where(allocation => allocation.ExpiresAt is null)
                    .Sum(allocation => (long)allocation.Items.GetValueOrDefault(item.Key))
            }).ToArray();
            var movements = allocations.Select(entry => new
            {
                customerId = entry.Key.Customer, requestId = entry.Key.Request, entry.Value.Items,
                status = entry.Value.ExpiresAt is null ? "written_off" : "reserved", entry.Value.ExpiresAt
            }).ToArray();
            return new { balances, movements };
        }
    }

    public bool Receive(string productId, int quantity)
    {
        lock (gate)
        {
            ReleaseExpired(DateTimeOffset.UtcNow);
            if (!available.TryGetValue(productId, out var current) ||
                (long)current + Reserved(productId) + quantity > int.MaxValue)
                return false;

            available[productId] = current + quantity;
            return true;
        }
    }

    private long Reserved(string productId) => allocations.Values.Where(allocation => allocation.ExpiresAt is not null)
        .Sum(allocation => (long)allocation.Items.GetValueOrDefault(productId));

    private void ReleaseExpired(DateTimeOffset now)
    {
        foreach (var (expiredKey, expired) in allocations.Where(entry => entry.Value.ExpiresAt <= now).ToArray())
        {
            foreach (var (product, quantity) in expired.Items)
                available[product] += quantity;

            allocations.Remove(expiredKey);
        }
    }

    private sealed record Allocation(Dictionary<string, int> Items, DateTimeOffset? ExpiresAt);
}
