using System.Net.Http.Json;
using BG.BegunOk.Orders.Api.IntegrationTests.Clients.Dto;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients.SubClients;

/// <summary>
/// HTTP-вызовы контроллера CustomerOrders.
/// </summary>
public sealed class CustomerOrdersClient(HttpClient client)
{
    public Task<HttpResponseMessage> GetAsync(string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Get, "/api/orders", correlationId);
    }

    public Task<HttpResponseMessage> GetAsync(Guid id, string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Get, $"/api/orders/{id}", correlationId);
    }

    public Task<HttpResponseMessage> CheckoutAsync(CheckoutRequest request, string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Post, "/api/orders", correlationId, JsonContent.Create(request));
    }

    public Task<HttpResponseMessage> ReserveAsync(CheckoutRequest request, string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Post, "/api/orders/reserve", correlationId, JsonContent.Create(request));
    }
}
