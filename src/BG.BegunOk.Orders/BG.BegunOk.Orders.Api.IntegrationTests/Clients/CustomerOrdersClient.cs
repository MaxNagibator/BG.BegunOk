using System.Net.Http.Json;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients;

/// <summary>
/// HTTP-вызовы контроллера CustomerOrders.
/// </summary>
public sealed class CustomerOrdersClient(HttpClient client)
{
    public Task<HttpResponseMessage> GetAsync()
    {
        return client.GetAsync("/api/orders");
    }

    public Task<HttpResponseMessage> GetAsync(Guid id)
    {
        return client.GetAsync($"/api/orders/{id}");
    }

    public Task<HttpResponseMessage> CheckoutAsync(Guid requestId)
    {
        return client.PostAsJsonAsync("/api/orders", OrderBody(requestId));
    }

    public Task<HttpResponseMessage> ReserveAsync(Guid requestId)
    {
        return client.PostAsJsonAsync("/api/orders/reserve", OrderBody(requestId));
    }

    private static object OrderBody(Guid requestId)
    {
        return new { requestId, address = "Улица Садовая, 15", items = new[] { new { productId = "milk", quantity = 1 } }, paymentMethod = "mock" };
    }
}
