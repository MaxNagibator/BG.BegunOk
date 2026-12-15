using BG.BegunOk.WareHouse.Repo.Models;
using Dapper;
using Npgsql;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public sealed class PostgresAllocationReader(NpgsqlDataSource dataSource)
{
    public IReadOnlyList<Allocation> GetAllocations()
    {
        using var connection = dataSource.OpenConnection();
        return ReadAllocations(connection);
    }

    public static IReadOnlyList<Allocation> ReadAllocations(NpgsqlConnection connection,
        NpgsqlTransaction? transaction = null, bool includeExpired = false)
    {
        var rows = connection.Query<AllocationReadRow>("""
            SELECT a.customer_id AS CustomerId, a.request_id AS RequestId, a.expires_at AS ExpiresAt,
                   p.article, i.quantity
            FROM public.allocations a
            LEFT JOIN public.allocation_items i USING (customer_id, request_id)
            LEFT JOIN public.products p ON p.id = i.product_id
            WHERE @includeExpired OR a.expires_at IS NULL OR a.expires_at > statement_timestamp()
            """, new { includeExpired }, transaction);

        var allocations = new Dictionary<(Guid, Guid), Allocation>();
        foreach (var row in rows)
        {
            var key = (row.CustomerId, row.RequestId);
            if (!allocations.TryGetValue(key, out var allocation))
            {
                allocation = new Allocation(row.CustomerId, row.RequestId, row.ExpiresAt, new Dictionary<string, int>());
                allocations.Add(key, allocation);
            }

            if (row.Article is not null && row.Quantity is int quantity)
                allocation.Items.Add(row.Article, quantity);
        }

        return allocations.Values.ToArray();
    }
}
