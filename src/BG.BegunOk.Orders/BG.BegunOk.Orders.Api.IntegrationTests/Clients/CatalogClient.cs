using System.Net.Http.Json;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients;

/// <summary>
/// HTTP-вызовы контроллера Catalog.
/// </summary>
public sealed class CatalogClient(HttpClient client)
{
    public Task<HttpResponseMessage> GetAsync()
    {
        return client.GetAsync("/api/catalog");
    }
}
