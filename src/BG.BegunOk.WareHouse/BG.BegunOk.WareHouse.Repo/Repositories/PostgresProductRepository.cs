using BG.BegunOk.WareHouse.Repo.Models;
using Dapper;
using Npgsql;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public sealed class PostgresProductRepository(NpgsqlConnection connection, NpgsqlTransaction transaction)
    : IProductRepository
{
    public Product? FindProduct(string article)
    {
        return connection.QuerySingleOrDefault<Product>("SELECT id, article, name, available, is_deleted AS IsDeleted FROM public.products WHERE article = @article AND NOT is_deleted",
            new { article }, transaction);
    }

    public Product? FindProduct(Guid id)
    {
        return connection.QuerySingleOrDefault<Product>(
            "SELECT id, article, name, available, is_deleted AS IsDeleted FROM public.products WHERE id = @id AND NOT is_deleted",
            new { id }, transaction);
    }

    public IReadOnlyList<Product> GetProducts(bool includeDeleted = false)
    {
        return connection.Query<Product>("""
            SELECT id, article, name, available, is_deleted AS IsDeleted
            FROM public.products WHERE @includeDeleted OR NOT is_deleted
            ORDER BY article COLLATE "C"
            """, new { includeDeleted }, transaction).AsList();
    }

    public bool CreateProduct(string id, string name)
    {
        return connection.Execute("""
            INSERT INTO public.products (article, name, available) VALUES (@id, @name, 0)
            ON CONFLICT (article) DO UPDATE SET name = EXCLUDED.name WHERE products.name IS NULL AND NOT products.is_deleted
            """, new { id, name }, transaction) != 0;
    }

    public void SyncCatalogProduct(string article, string name, long revision)
    {
        connection.Execute("""
            INSERT INTO public.products (article, name, available, catalog_revision)
            VALUES (@article, @name, 0, @revision)
            ON CONFLICT (article) DO UPDATE SET name = EXCLUDED.name,
                catalog_revision = EXCLUDED.catalog_revision, is_deleted = false
            WHERE products.catalog_revision < EXCLUDED.catalog_revision
            """, new { article, name, revision }, transaction);
    }

    public bool UpdateProduct(Guid id, string name)
    {
        return connection.Execute("UPDATE public.products SET name = @name WHERE id = @id AND NOT is_deleted",
            new { id, name }, transaction) != 0;
    }

    public bool DeleteProduct(Guid id)
    {
        return connection.Execute("""
            UPDATE public.products SET is_deleted = true
            WHERE id = @id AND NOT is_deleted AND available = 0
                AND NOT EXISTS (
                    SELECT 1 FROM public.allocation_items i
                    JOIN public.allocations a USING (customer_id, request_id)
                    WHERE i.product_id = @id AND a.expires_at IS NOT NULL
                )
            """, new { id }, transaction) != 0;
    }

    public void UpdateAvailable(string article, int available)
    {
        connection.Execute("UPDATE public.products SET available = @available WHERE article = @article",
            new { article, available }, transaction);
    }
}
