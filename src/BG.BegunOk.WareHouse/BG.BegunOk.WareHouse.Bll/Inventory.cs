namespace BG.BegunOk.WareHouse.Bll;

public sealed class Inventory(IInventoryRepository repository)
{


    public bool RegisterProduct(string id, string name) =>
        repository.WithInventory((available, _, records) =>
        {
            if (!available.TryAdd(id, 0) && records.Products.ContainsKey(id))
                return false;

            records.Products.Add(id, name);
            return true;
        });

    public void RegisterSupplier(string name, string? contact) =>
        repository.WithInventory((_, _, records) =>
        {
            var id = Guid.NewGuid();
            records.Suppliers.Add(id, new Supplier(id, name, contact));
            return id;
        });

    public bool UpdateProduct(string id, string name) =>
        repository.WithInventory((available, _, records) =>
        {
            if (!available.ContainsKey(id))
                return false;

            records.Products[id] = name;
            return true;
        });

    public bool UpdateSupplier(Guid id, string name, string? contact) =>
        repository.WithInventory((_, _, records) =>
        {
            if (!records.Suppliers.ContainsKey(id))
                return false;

            records.Suppliers[id] = new Supplier(id, name, contact);
            return true;
        });

    public bool MoveStock(Guid supplierId, string productId, int quantity, bool inbound) =>
        repository.WithInventory((available, allocations, records) =>
        {
            var now = DateTimeOffset.UtcNow;
            ReleaseExpired(available, allocations, now);
            if (!records.Suppliers.ContainsKey(supplierId) || !available.TryGetValue(productId, out var current))
                return false;

            if (inbound
                ? (long)current + Reserved(allocations, productId) + quantity > int.MaxValue
                : current < quantity)
                return false;

            available[productId] = inbound ? current + quantity : current - quantity;
            records.SupplierMovements.Add(new SupplierMovement(supplierId, productId, quantity, inbound, now));
            return true;
        });

    public bool Allocate((Guid Customer, Guid Request) key, Dictionary<string, int> items, bool checkout)
    {
        return repository.WithInventory((available, allocations, records) =>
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
        return repository.WithInventory((available, allocations, records) =>
        {
            ReleaseExpired(available, allocations, DateTimeOffset.UtcNow);
            var balances = available.OrderBy(item => item.Key, StringComparer.Ordinal).Select(item => new StockBalance(
                item.Key, item.Value, Reserved(allocations, item.Key),
                allocations.Values.Where(allocation => allocation.ExpiresAt is null)
                    .Sum(allocation => (long)allocation.Items.GetValueOrDefault(item.Key)))).ToArray();
            var movements = allocations.Select(entry => new StockMovement(
                entry.Key.Customer, entry.Key.Request, entry.Value.Items,
                entry.Value.ExpiresAt is null ? "written_off" : "reserved", entry.Value.ExpiresAt)).ToArray();
            return new InventorySnapshot(balances, movements, new Dictionary<string, string>(records.Products),
                records.Suppliers.Values.OrderBy(supplier => supplier.Name).ToArray(),
                records.SupplierMovements.AsEnumerable().Reverse().ToArray());
        });
    }

    public bool Receive(string productId, int quantity)
    {
        return repository.WithInventory((available, allocations, records) =>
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

public sealed record InventorySnapshot(StockBalance[] Balances, StockMovement[] Movements,
    Dictionary<string, string> Products, Supplier[] Suppliers, SupplierMovement[] SupplierMovements);
public sealed record Supplier(Guid Id, string Name, string? Contact);
public sealed record SupplierMovement(Guid SupplierId, string ProductId, int Quantity, bool Inbound, DateTimeOffset At);
public sealed record StockBalance(string ProductId, int Available, long Reserved, long WrittenOff);
public sealed record StockMovement(Guid CustomerId, Guid RequestId, Dictionary<string, int> Items,
    string Status, DateTimeOffset? ExpiresAt);
