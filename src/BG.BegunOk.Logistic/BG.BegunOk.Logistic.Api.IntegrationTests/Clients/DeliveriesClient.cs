using System.Net.Http.Json;

namespace BG.BegunOk.Logistic.Api.IntegrationTests.Clients;

/// <summary>
/// HTTP-вызовы контроллера Deliveries.
/// </summary>
public sealed class DeliveriesClient(HttpClient client)
{
    private const string Route = "/api/staff/deliveries";

    public Task<HttpResponseMessage> GetAsync()
    {
        return client.GetAsync(Route);
    }

    public Task<HttpResponseMessage> GetAsync(Guid customerId, Guid orderId)
    {
        return client.GetAsync($"{Route}/{customerId}/{orderId}");
    }

    public async Task<HttpResponseMessage> PutAsync(Guid customerId, Guid orderId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/internal/deliveries/{customerId}/{orderId}");
        request.Headers.Add("X-Logistic-Key", ApiFixture.InternalKey);
        request.Content = JsonContent.Create(new
        {
            address = "Улица Садовая, 15",
            items = new[] { new { productId = "milk", name = "Молоко", quantity = 1 } },
            createdAt = DateTimeOffset.UtcNow
        });
        return await client.SendAsync(request);
    }
}
