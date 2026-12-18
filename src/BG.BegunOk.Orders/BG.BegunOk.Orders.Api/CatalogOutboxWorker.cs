using BG.BegunOk.Orders.Repo.Models;
using BG.BegunOk.Orders.Repo.Repositories;

namespace BG.BegunOk.Orders.Api;

/// <summary>
/// Доставляет изменения каталога во внутренний API склада.
/// </summary>
public sealed class CatalogOutboxWorker(PostgresCatalogOutbox outbox, IHttpClientFactory clients,
    ILogger<CatalogOutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await outbox.DispatchAsync(DeliverAsync, stoppingToken))
                    continue;
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Catalog outbox processing failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task<bool> DeliverAsync(CatalogOutboxEntry entry, CancellationToken cancellationToken)
    {
        try
        {
            using var client = clients.CreateClient("warehouse-catalog");
            using var response = await client.PutAsJsonAsync("internal/catalog-products",
                new { entry.Article, entry.Name, entry.Revision }, cancellationToken);
            if (response.IsSuccessStatusCode)
                return true;

            logger.LogWarning("Warehouse rejected catalog product {ProductId}, revision {Revision}, HTTP {StatusCode}.",
                entry.ProductId, entry.Revision, (int)response.StatusCode);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested &&
            exception is HttpRequestException or OperationCanceledException)
        {
            logger.LogWarning("Warehouse catalog request failed for {ProductId}, revision {Revision}, {ErrorType}.",
                entry.ProductId, entry.Revision, exception.GetType().Name);
        }

        return false;
    }
}
