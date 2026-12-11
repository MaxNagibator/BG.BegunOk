internal sealed class Inventory(Dictionary<string, int> available)
{
    private readonly object gate = new();
    private readonly Dictionary<(Guid Customer, Guid Request), Allocation> allocations = new();

    public bool Allocate((Guid Customer, Guid Request) key, Dictionary<string, int> items, bool checkout)
    {
        lock (gate)
        {
            var now = DateTimeOffset.UtcNow;
            foreach (var (expiredKey, expired) in allocations.Where(entry => entry.Value.ExpiresAt <= now).ToArray())
            {
                foreach (var (product, quantity) in expired.Items)
                    available[product] += quantity;

                allocations.Remove(expiredKey);
            }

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

    private sealed record Allocation(Dictionary<string, int> Items, DateTimeOffset? ExpiresAt);
}
