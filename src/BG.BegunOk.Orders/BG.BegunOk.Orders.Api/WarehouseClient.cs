using BG.BegunOk.Orders.Bll;
using System.Net;
using Microsoft.Extensions.Diagnostics.HealthChecks;

internal sealed class WarehouseClient(HttpClient client) : IHealthCheck, IWarehouse
{
    public async Task<AllocationResult> AllocateAsync(Order order, bool checkout, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.PutAsJsonAsync($"stock/{order.CustomerId}/{order.Id}", new
            {
                Items = order.Items.ToDictionary(item => item.ProductId, item => item.Quantity),
                Checkout = checkout
            }, cancellationToken);
            return response.StatusCode switch
            {
                HttpStatusCode.NoContent => AllocationResult.Allocated,
                HttpStatusCode.Conflict => AllocationResult.Conflict,
                _ => AllocationResult.Unavailable
            };
        }
        catch (HttpRequestException)
        {
            return AllocationResult.Unavailable;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AllocationResult.Unavailable;
        }
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync("healthz", cancellationToken);
        return response.IsSuccessStatusCode ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
    }
}
