using System.Net.Http.Json;
using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

/// <summary>
/// Вызывает внутреннюю синхронизацию карточек на складе.
/// </summary>
public sealed class CatalogSyncClient(HttpClient client)
{
    public async Task<HttpResponseMessage> SyncAsync(SyncProductRequest product, string key, string? correlationId = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/internal/catalog-products")
        {
            Content = JsonContent.Create(product)
        };
        request.Headers.Add("X-Catalog-Key", key);
        if (correlationId is not null)
            request.Headers.Add("X-Correlation-ID", correlationId);
        return await client.SendAsync(request);
    }
}
