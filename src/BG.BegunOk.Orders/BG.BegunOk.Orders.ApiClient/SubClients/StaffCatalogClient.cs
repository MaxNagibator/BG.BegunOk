using System.Net.Http.Json;
using BG.BegunOk.Orders.ApiClient.Dto;

namespace BG.BegunOk.Orders.ApiClient.SubClients;

/// <summary>
/// Выполняет операции управления каталогом заказов.
/// </summary>
public sealed class StaffCatalogClient(HttpClient client)
{
    private const string Route = "/api/staff/catalog/products";

    public Task<HttpResponseMessage> GetAsync(string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Get, Route, correlationId);
    }

    public Task<HttpResponseMessage> CreateAsync(CreateProductRequest request, string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Post, Route, correlationId, JsonContent.Create(request));
    }

    public Task<HttpResponseMessage> UpdateAsync(string id, UpdateProductRequest request, string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Put, ProductRoute(id), correlationId, JsonContent.Create(request));
    }

    public Task<HttpResponseMessage> DeleteAsync(string id, long revision, string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Delete,
            FormattableString.Invariant($"{ProductRoute(id)}?revision={revision}"), correlationId);
    }

    private static string ProductRoute(string id)
    {
        return $"{Route}/{Uri.EscapeDataString(id)}";
    }
}
