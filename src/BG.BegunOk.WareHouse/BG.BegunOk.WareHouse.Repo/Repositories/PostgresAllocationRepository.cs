using BG.BegunOk.WareHouse.Repo.Models;
using Dapper;
using Npgsql;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public sealed class PostgresAllocationRepository(NpgsqlConnection connection, NpgsqlTransaction transaction)
    : IAllocationRepository
{
    public Allocation? FindAllocation(Guid customerId, Guid requestId)
    {
        var key = new { customerId, requestId };
        var header = connection.QuerySingleOrDefault<AllocationHeader>("""
            SELECT customer_id AS CustomerId, request_id AS RequestId, expires_at AS ExpiresAt
            FROM public.allocations WHERE customer_id = @customerId AND request_id = @requestId
            """, key, transaction);
        if (header is null)
            return null;

        var allocation = new Allocation(customerId, requestId, header.ExpiresAt, new Dictionary<string, int>());
        foreach (var item in connection.Query<AllocationItem>("""
            SELECT i.customer_id AS CustomerId, i.request_id AS RequestId, p.article AS ProductId, i.quantity
            FROM public.allocation_items i JOIN public.products p ON p.id = i.product_id
            WHERE i.customer_id = @customerId AND i.request_id = @requestId
            """, key, transaction))
        {
            allocation.Items.Add(item.ProductId, item.Quantity);
        }
        return allocation;
    }

    public IReadOnlyList<Allocation> ListAllocations()
    {
        return PostgresAllocationReader.ReadAllocations(connection, transaction, includeExpired: true);
    }

    public void CreateAllocation(Allocation allocation)
    {
        connection.Execute("""
            INSERT INTO public.allocations (customer_id, request_id, expires_at)
            VALUES (@CustomerId, @RequestId, @ExpiresAt)
            """, allocation, transaction);
        foreach (var (productId, quantity) in allocation.Items)
        {
            connection.Execute("""
                INSERT INTO public.allocation_items (customer_id, request_id, product_id, quantity)
                VALUES (@CustomerId, @RequestId, (SELECT id FROM public.products WHERE article = @productId), @quantity)
                """, new { allocation.CustomerId, allocation.RequestId, productId, quantity }, transaction);
        }
    }

    public void CompleteAllocation(Guid customerId, Guid requestId)
    {
        connection.Execute("""
            UPDATE public.allocations SET expires_at = NULL WHERE customer_id = @customerId AND request_id = @requestId
            """, new { customerId, requestId }, transaction);
    }

    // todo выглядит как хуйня. фоновая джоба, или из вне пусть указывают, что резерв снят. снаружи резервировали, снаружи пусть и снимают резервацию.
    public void ReleaseExpiredAllocations(DateTime now)
    {
        connection.Execute("""
            WITH expired_items AS (
                DELETE FROM public.allocation_items i USING public.allocations a
                WHERE (i.customer_id, i.request_id) = (a.customer_id, a.request_id) AND a.expires_at <= @now
                RETURNING i.product_id, i.quantity
            ), totals AS (
                SELECT product_id, sum(quantity) AS quantity FROM expired_items GROUP BY product_id
            )
            UPDATE public.products p SET available = p.available + totals.quantity
            FROM totals WHERE p.id = totals.product_id;

            DELETE FROM public.allocations WHERE expires_at <= @now;
            """, new { now }, transaction);
    }

    public long GetReservedQuantity(string productId)
    {
        return connection.QuerySingle<long>("""
            SELECT coalesce(sum(i.quantity), 0)
            FROM public.allocation_items i JOIN public.allocations a USING (customer_id, request_id)
            WHERE i.product_id = (SELECT id FROM public.products WHERE article = @productId) AND a.expires_at IS NOT NULL
            """, new { productId }, transaction);
    }
}
