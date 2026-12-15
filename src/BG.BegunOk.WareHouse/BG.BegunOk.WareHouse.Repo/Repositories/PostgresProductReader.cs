using BG.BegunOk.WareHouse.Repo.Models;
using Dapper;
using Npgsql;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public sealed class PostgresProductReader(NpgsqlDataSource dataSource, Dictionary<string, int> initialStock)
{
    public IReadOnlyList<Product> GetProducts()
    {
        using var connection = dataSource.OpenConnection();
        return connection.Query<Product>("""
            SELECT id, article, name, available, is_deleted AS IsDeleted
            FROM (
                SELECT id, article, name, available, is_deleted
                FROM public.products WHERE NOT is_deleted
                UNION ALL
                SELECT md5('begunok.warehouse:' || seed.article)::uuid, seed.article, NULL, seed.available, false
                FROM unnest(@ids::text[], @quantities::integer[]) AS seed(article, available)
                WHERE EXISTS (SELECT 1 FROM public.inventory WHERE id = 1 AND NOT initialized)
                    AND NOT EXISTS (SELECT 1 FROM public.products p WHERE p.article = seed.article)
            ) AS products
            ORDER BY article COLLATE "C"
            """, new { ids = initialStock.Keys.ToArray(), quantities = initialStock.Values.ToArray() }).AsList();
    }
}
