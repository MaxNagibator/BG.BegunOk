using BG.BegunOk.Orders.Bll;
using BG.BegunOk.Orders.Bll.Models;
using Npgsql;

namespace BG.BegunOk.Orders.Repo.Repositories;

/// <summary>
/// Хранит каталог и записывает синхронизацию в одном SQL-операторе с карточкой.
/// </summary>
public sealed class PostgresCatalogRepository(NpgsqlDataSource dataSource) : ICatalogRepository
{
    private const string Select = """
        SELECT p.id, p.article, p.name, p.category, p.size, p.price, p.icon, p.color,
            p.revision, p.is_deleted, EXISTS (
                SELECT 1 FROM public.catalog_outbox o WHERE o.product_id = p.id
            )
        FROM public.catalog_products p
        """;

    private const string Enqueue = """
        INSERT INTO public.catalog_outbox (product_id, article, name, revision)
        SELECT id, article, name, revision FROM changed
        ON CONFLICT (product_id) DO UPDATE SET article = EXCLUDED.article, name = EXCLUDED.name,
            revision = EXCLUDED.revision, next_attempt_at = now()
        """;

    public Task<Product[]> GetProductsAsync(CancellationToken cancellationToken)
    {
        return ReadAsync(Select + "\nWHERE NOT p.is_deleted ORDER BY p.name, p.id", cancellationToken);
    }

    public Task<Product[]> GetProductsAsync(string[] ids, CancellationToken cancellationToken)
    {
        return ReadAsync(Select + "\nWHERE NOT p.is_deleted AND p.id = ANY($1)", cancellationToken, (object)ids);
    }

    public async Task<Product?> FindByIdAsync(string id, CancellationToken cancellationToken)
    {
        return (await ReadAsync(Select + "\nWHERE p.id = $1", cancellationToken, id)).SingleOrDefault();
    }

    public async Task<Product?> FindByArticleAsync(string article, CancellationToken cancellationToken)
    {
        return (await ReadAsync(Select + "\nWHERE p.article = $1", cancellationToken, article)).SingleOrDefault();
    }

    public Task<bool> CreateAsync(string id, string article, ProductDetails details, CancellationToken cancellationToken)
    {
        const string change = """
            WITH changed AS (
                INSERT INTO public.catalog_products (id, article, name, category, size, price, icon, color)
                VALUES ($1, $2, $3, $4, $5, $6, '📦', 'blue')
                ON CONFLICT (article) DO NOTHING
                RETURNING id, article, name, revision
            )
            """;
        return WriteAsync(change + "\n" + Enqueue, cancellationToken, id, article, details.Name,
            details.Category, details.Size, details.Price);
    }

    public Task<bool> UpdateAsync(string id, long revision, ProductDetails details, CancellationToken cancellationToken)
    {
        const string change = """
            WITH changed AS (
                UPDATE public.catalog_products SET name = $3, category = $4, size = $5, price = $6,
                    revision = revision + 1
                WHERE id = $1 AND revision = $2 AND NOT is_deleted
                RETURNING id, article, name, revision
            )
            """;
        return WriteAsync(change + "\n" + Enqueue, cancellationToken, id, revision, details.Name,
            details.Category, details.Size, details.Price);
    }

    public Task<bool> DeleteAsync(string id, long revision, CancellationToken cancellationToken)
    {
        return WriteAsync("""
            UPDATE public.catalog_products SET is_deleted = true, revision = revision + 1
            WHERE id = $1 AND revision = $2 AND NOT is_deleted
            """, cancellationToken, id, revision);
    }

    private async Task<Product[]> ReadAsync(string sql, CancellationToken cancellationToken, params object[] values)
    {
        await using var command = CreateCommand(sql, values);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var products = new List<Product>();
        while (await reader.ReadAsync(cancellationToken))
            products.Add(new Product(reader.GetString(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4), reader.GetInt32(5), reader.GetString(6),
                reader.GetString(7), reader.GetInt64(8), reader.GetBoolean(9), reader.GetBoolean(10)));
        return products.ToArray();
    }

    private async Task<bool> WriteAsync(string sql, CancellationToken cancellationToken, params object[] values)
    {
        await using var command = CreateCommand(sql, values);
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private NpgsqlCommand CreateCommand(string sql, object[] values)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var value in values)
            command.Parameters.Add(new NpgsqlParameter { Value = value });
        return command;
    }
}
