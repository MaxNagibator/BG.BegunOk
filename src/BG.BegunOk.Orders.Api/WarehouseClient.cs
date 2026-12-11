using System.Net;
using Microsoft.Extensions.Diagnostics.HealthChecks;

internal sealed class WarehouseClient(HttpClient client) : IHealthCheck
{
    public async Task<HttpStatusCode> AllocateAsync(Order order, bool checkout, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.PutAsJsonAsync($"stock/{order.CustomerId}/{order.Id}", new
            {
                Items = order.Items.ToDictionary(item => item.ProductId, item => item.Quantity),
                Checkout = checkout
            }, cancellationToken);
            return response.StatusCode;
        }
        catch (HttpRequestException)
        {
            return HttpStatusCode.ServiceUnavailable;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HttpStatusCode.ServiceUnavailable;
        }
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync("healthz", cancellationToken);
        return response.IsSuccessStatusCode ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
    }
}
