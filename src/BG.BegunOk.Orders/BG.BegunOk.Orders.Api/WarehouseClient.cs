using BG.BegunOk.Orders.Api;
using BG.BegunOk.Orders.Bll;
using System.Net;
using Microsoft.Extensions.Diagnostics.HealthChecks;

internal sealed class WarehouseClient(HttpClient client, IHttpContextAccessor contextAccessor, IConfiguration configuration) : IHealthCheck, IWarehouse
{
    public async Task<AllocationResult> AllocateAsync(Order order, IReadOnlyDictionary<string, int> articles, bool checkout, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, $"stock/{order.CustomerId}/{order.Id}")
            {
                Content = JsonContent.Create(new
                {
                    Items = articles,
                    Checkout = checkout
                })
            };
            if (contextAccessor.HttpContext?.TraceIdentifier is { } correlationId)
                request.Headers.Add(RequestLoggingMiddleware.CorrelationHeader, correlationId);

            using var response = await client.SendAsync(request, cancellationToken);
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

    public async Task<IReadOnlyDictionary<string, int>> GetAvailableStockAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "internal/catalog-availability");
            if (configuration["Warehouse:CatalogIngressKey"] is { Length: > 0 } key)
                request.Headers.Add("X-Catalog-Key", key);
            if (contextAccessor.HttpContext?.TraceIdentifier is { } correlationId)
                request.Headers.Add(RequestLoggingMiddleware.CorrelationHeader, correlationId);

            using var response = await client.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var balances = await response.Content.ReadFromJsonAsync<Dictionary<string, int>>(cancellationToken);
            if (balances is not null)
                return balances;
        }
        catch (Exception exception) when (exception is HttpRequestException or System.Text.Json.JsonException ||
            exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new BusinessUnavailableException("Склад временно недоступен.");
        }

        throw new BusinessUnavailableException("Склад временно недоступен.");
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync("healthz", cancellationToken);
        return response.IsSuccessStatusCode ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
    }
}
