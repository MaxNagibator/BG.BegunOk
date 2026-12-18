using BG.BegunOk.Orders.ApiClient.Dto;

namespace BG.BegunOk.Orders.ApiClient.SubClients;

/// <summary>
/// HTTP-вызовы контроллера Catalog.
/// </summary>
public sealed class CatalogClient(HttpClient client)
{
    /// <summary>
    /// Читает карточки покупательского каталога.
    /// </summary>
    public Task<ProductResponse[]?> GetProductsAsync(string? correlationId = null)
    {
        return OrdersHttpRequests.GetJsonAsync<ProductResponse[]>(client, "/api/catalog", correlationId);
    }

    public Task<HttpResponseMessage> GetAsync(string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Get, "/api/catalog", correlationId);
    }
}
