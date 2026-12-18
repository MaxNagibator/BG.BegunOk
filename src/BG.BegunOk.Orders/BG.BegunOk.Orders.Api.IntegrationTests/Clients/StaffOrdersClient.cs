using System.Net.Http.Json;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients;

/// <summary>
/// HTTP-вызовы контроллера StaffOrders.
/// </summary>
public sealed class StaffOrdersClient(HttpClient client)
{
    private const string Route = "/api/staff/orders";

    public Task<HttpResponseMessage> GetAsync()
    {
        return client.GetAsync(Route);
    }

    public Task<HttpResponseMessage> GetAsync(Guid customer, Guid id)
    {
        return client.GetAsync($"{Route}/{customer}/{id}");
    }

    public Task<HttpResponseMessage> UpdateStatusAsync(Guid customer, Guid id, string status)
    {
        return client.PatchAsJsonAsync($"{Route}/{customer}/{id}/status", new { status });
    }
}
