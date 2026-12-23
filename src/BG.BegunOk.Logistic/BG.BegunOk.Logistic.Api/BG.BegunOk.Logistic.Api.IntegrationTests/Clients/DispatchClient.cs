using System.Net.Http.Json;

namespace BG.BegunOk.Logistic.Api.IntegrationTests.Clients;

/// <summary>
/// Вызывает операции очереди доставки от выбранной роли.
/// </summary>
public sealed class DispatchClient(HttpClient client, bool courier = false)
{
    private string Route { get; } = courier ? "/api/logistic/courier" : "/api/logistic/dispatch";

    public Task<HttpResponseMessage> GetAsync()
    {
        return client.GetAsync(Route);
    }

    public Task<HttpResponseMessage> GetHistoryAsync(Guid customerId, Guid orderId)
    {
        return client.GetAsync($"{Route}/{customerId}/{orderId}/history");
    }

    public Task<HttpResponseMessage> ApplyAsync(Guid customerId, Guid orderId, string action)
    {
        return client.PutAsync($"{Route}/{customerId}/{orderId}/{action}", null);
    }

    public Task<HttpResponseMessage> AssignAsync(Guid customerId, Guid orderId, Guid courierId)
    {
        return client.PutAsJsonAsync($"{Route}/{customerId}/{orderId}/courier", new { courierId });
    }
}
