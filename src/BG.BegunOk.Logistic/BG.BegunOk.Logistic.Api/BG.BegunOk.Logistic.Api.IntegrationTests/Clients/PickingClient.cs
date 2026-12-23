namespace BG.BegunOk.Logistic.Api.IntegrationTests.Clients;

/// <summary>
/// Вызывает очередь сборщика и отметку о готовности.
/// </summary>
public sealed class PickingClient(HttpClient client)
{
    private const string Route = "/api/logistic/picker";

    public Task<HttpResponseMessage> GetAsync()
    {
        return client.GetAsync(Route);
    }

    public Task<HttpResponseMessage> ReadyAsync(Guid customerId, Guid orderId)
    {
        return client.PutAsync($"{Route}/{customerId}/{orderId}/ready", null);
    }
}
