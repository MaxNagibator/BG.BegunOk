using BG.BegunOk.Orders.Repo.Models;
using Npgsql;

namespace BG.BegunOk.Orders.Repo.Repositories;

/// <summary>
/// Отправляет накопленные изменения с блокировкой записи между экземплярами сервиса.
/// </summary>
public sealed class PostgresCatalogOutbox(NpgsqlDataSource dataSource)
{
    public async Task<bool> DispatchAsync(Func<CatalogOutboxEntry, CancellationToken, Task<bool>> deliver,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var select = new NpgsqlCommand("""
            SELECT product_id, article, name, revision FROM public.catalog_outbox
            WHERE next_attempt_at <= now() ORDER BY next_attempt_at, product_id
            LIMIT 1 FOR UPDATE SKIP LOCKED
            """, connection, transaction);
        CatalogOutboxEntry entry;
        await using (var reader = await select.ExecuteReaderAsync(cancellationToken))
        {
            if (!await reader.ReadAsync(cancellationToken))
                return false;
            entry = new CatalogOutboxEntry(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetInt64(3));
        }

        var delivered = await deliver(entry, cancellationToken);
        await using var finish = new NpgsqlCommand(delivered
            ? "DELETE FROM public.catalog_outbox WHERE product_id = $1"
            : "UPDATE public.catalog_outbox SET next_attempt_at = now() + interval '30 seconds' WHERE product_id = $1",
            connection, transaction);
        finish.Parameters.Add(new NpgsqlParameter<string> { TypedValue = entry.ProductId });
        await finish.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
