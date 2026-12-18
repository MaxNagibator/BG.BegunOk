namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients.SubClients;

/// <summary>
/// HTTP-вызовы контроллера Catalog.
/// </summary>
public sealed class CatalogClient(HttpClient client)
{
    public Task<HttpResponseMessage> GetAsync(string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Get, "/api/catalog", correlationId);
    }
}
