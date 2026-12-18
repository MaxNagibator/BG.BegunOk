using BG.BegunOk.Orders.ApiClient.SubClients;

namespace BG.BegunOk.Orders.ApiClient;

/// <summary>
/// Собирает HTTP-сабклиенты API заказов.
/// </summary>
public sealed class OrdersApiClient(HttpClient client)
{
    public CatalogClient Catalog { get; } = new(client);
    public CustomerOrdersClient CustomerOrders { get; } = new(client);
    public StaffOrdersClient StaffOrders { get; } = new(client);
    public StaffCatalogClient StaffCatalog { get; } = new(client);

    public Task<HttpResponseMessage> GetHealthAsync(string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Get, "/healthz", correlationId);
    }

    public Task<string> GetOpenApiAsync(string? correlationId = null)
    {
        return OrdersHttpRequests.GetStringAsync(client, "/swagger/v1/swagger.json", correlationId);
    }
}
