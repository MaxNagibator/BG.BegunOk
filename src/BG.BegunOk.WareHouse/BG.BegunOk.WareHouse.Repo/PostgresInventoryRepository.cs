using BG.BegunOk.WareHouse.Bll;
using Dapper;
using Npgsql;

namespace BG.BegunOk.WareHouse.Repo;

public sealed class PostgresInventoryRepository(NpgsqlDataSource dataSource, Dictionary<string, int> initialStock)
    : IInventoryRepository
{
    public TResult WithInventory<TResult>(Func<Dictionary<string, int>,
        Dictionary<(Guid Customer, Guid Request), Allocation>, WarehouseRecords, TResult> operation)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();

        // Serialize stock operations so reservations and supplier movements share one consistent balance.
        var initialized = connection.QuerySingle<bool>(
            "SELECT initialized FROM public.inventory WHERE id = 1 FOR UPDATE", transaction: transaction);

        using var rows = connection.QueryMultiple("""
            SELECT id, name, available FROM public.products;
            SELECT id, name, contact FROM public.suppliers;
            SELECT customer_id AS CustomerId, request_id AS RequestId, expires_at AS ExpiresAt FROM public.allocations;
            SELECT customer_id AS CustomerId, request_id AS RequestId, product_id AS ProductId, quantity
            FROM public.allocation_items;
            SELECT supplier_id AS SupplierId, product_id AS ProductId, quantity, inbound, occurred_at AS OccurredAt
            FROM public.supplier_movements ORDER BY id;
            """, transaction: transaction);

        var storedProducts = rows.Read<ProductRow>().ToDictionary(product => product.Id);
        var storedSuppliers = rows.Read<Supplier>().ToDictionary(supplier => supplier.Id);
        var headers = rows.Read<AllocationRow>().ToArray();
        var items = rows.Read<AllocationItemRow>().ToLookup(item => (item.CustomerId, item.RequestId));
        var movements = rows.Read<MovementRow>().Select(item =>
            new SupplierMovement(item.SupplierId, item.ProductId, item.Quantity, item.Inbound, item.OccurredAt)).ToList();

        var available = storedProducts.ToDictionary(pair => pair.Key, pair => pair.Value.Available);
        if (!initialized)
            foreach (var (id, quantity) in initialStock)
                available.TryAdd(id, quantity);

        var storedAllocations = headers.ToDictionary(header => (header.CustomerId, header.RequestId), header =>
            new Allocation(items[(header.CustomerId, header.RequestId)].ToDictionary(item => item.ProductId, item => item.Quantity),
                header.ExpiresAt is DateTime expiresAt ? new DateTimeOffset(expiresAt) : null));

        var allocations = new Dictionary<(Guid Customer, Guid Request), Allocation>(storedAllocations);
        var records = new WarehouseRecords(
            storedProducts.Values.Where(product => product.Name is not null).ToDictionary(product => product.Id, product => product.Name!),
            new Dictionary<Guid, Supplier>(storedSuppliers), movements);
        var movementCount = movements.Count;
        var result = operation(available, allocations, records);

        var products = available.Select(pair => new ProductRow(pair.Key, records.Products.GetValueOrDefault(pair.Key), pair.Value));
        connection.Execute("""
            INSERT INTO public.products (id, name, available) VALUES (@Id, @Name, @Available)
            ON CONFLICT (id) DO UPDATE SET name = EXCLUDED.name, available = EXCLUDED.available
            """, products.Where(product => storedProducts.GetValueOrDefault(product.Id) != product), transaction);

        connection.Execute("""
            INSERT INTO public.suppliers (id, name, contact) VALUES (@Id, @Name, @Contact)
            ON CONFLICT (id) DO UPDATE SET name = EXCLUDED.name, contact = EXCLUDED.contact
            """, records.Suppliers.Values.Where(supplier => storedSuppliers.GetValueOrDefault(supplier.Id) != supplier), transaction);

        var removed = storedAllocations.Where(pair =>
            !allocations.TryGetValue(pair.Key, out var current) || current.Items != pair.Value.Items);
        foreach (var (key, _) in removed)
        {
            var parameters = new { CustomerId = key.Item1, RequestId = key.Item2 };
            connection.Execute("""
                DELETE FROM public.allocation_items WHERE customer_id = @CustomerId AND request_id = @RequestId;
                DELETE FROM public.allocations WHERE customer_id = @CustomerId AND request_id = @RequestId;
                """, parameters, transaction);
        }

        foreach (var (key, allocation) in allocations)
        {
            var header = new AllocationRow(key.Customer, key.Request, allocation.ExpiresAt?.UtcDateTime);
            if (storedAllocations.TryGetValue(key, out var previous) && previous.Items == allocation.Items)
            {
                if (previous.ExpiresAt != allocation.ExpiresAt)
                    connection.Execute("""
                        UPDATE public.allocations SET expires_at = @ExpiresAt
                        WHERE customer_id = @CustomerId AND request_id = @RequestId
                        """, header, transaction);
                continue;
            }

            connection.Execute("""
                INSERT INTO public.allocations (customer_id, request_id, expires_at)
                VALUES (@CustomerId, @RequestId, @ExpiresAt)
                """, header, transaction);
            connection.Execute("""
                INSERT INTO public.allocation_items (customer_id, request_id, product_id, quantity)
                VALUES (@CustomerId, @RequestId, @ProductId, @Quantity)
                """, allocation.Items.Select(item => new AllocationItemRow(key.Customer, key.Request, item.Key, item.Value)), transaction);
        }

        connection.Execute("""
            INSERT INTO public.supplier_movements (supplier_id, product_id, quantity, inbound, occurred_at)
            VALUES (@SupplierId, @ProductId, @Quantity, @Inbound, @OccurredAt)
            """, movements.Skip(movementCount).Select(item =>
            new MovementRow(item.SupplierId, item.ProductId, item.Quantity, item.Inbound, item.At.UtcDateTime)), transaction);

        if (!initialized)
            connection.Execute("UPDATE public.inventory SET initialized = true WHERE id = 1", transaction: transaction);

        transaction.Commit();
        return result;
    }

    private sealed record ProductRow(string Id, string? Name, int Available);
    private sealed record AllocationRow(Guid CustomerId, Guid RequestId, DateTime? ExpiresAt);
    private sealed record AllocationItemRow(Guid CustomerId, Guid RequestId, string ProductId, int Quantity);
    private sealed record MovementRow(Guid SupplierId, string ProductId, int Quantity, bool Inbound, DateTime OccurredAt);
}
