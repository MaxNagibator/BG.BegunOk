using BG.BegunOk.Orders.Bll;
using BG.BegunOk.Orders.Repo.Repositories;

internal sealed class DeliveryOutbox(PostgresDeliveryOutbox outbox, IHttpClientFactory clients,
    ILogger<DeliveryOutbox> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var client = clients.CreateClient("logistic");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await outbox.DispatchAsync((order, token) => DeliverAsync(client, order, token), stoppingToken))
                    continue;
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Could not process the delivery outbox.");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task<bool> DeliverAsync(HttpClient client, Order order, CancellationToken cancellationToken)
    {
        var delivery = new
        {
            order.Address,
            Items = order.Items.Select(item => new { item.ProductId, item.Name, item.Quantity }),
            order.CreatedAt
        };

        var delivered = false;
        try
        {
            using var response = await client.PutAsJsonAsync(
                $"internal/deliveries/{order.CustomerId}/{order.Id}", delivery, cancellationToken);
            delivered = response.IsSuccessStatusCode;
            if (!delivered)
                logger.LogWarning("Logistic API returned HTTP {StatusCode}.", (int)response.StatusCode);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested &&
            exception is HttpRequestException or OperationCanceledException)
        {
            logger.LogWarning("Logistic API request failed ({ErrorType}).", exception.GetType().Name);
        }

        return delivered;
    }
}
