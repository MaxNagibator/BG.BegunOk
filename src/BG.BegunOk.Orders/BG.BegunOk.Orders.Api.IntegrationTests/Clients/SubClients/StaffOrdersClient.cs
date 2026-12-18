using System.Net.Http.Json;
using BG.BegunOk.Orders.Api.IntegrationTests.Clients.Dto;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients.SubClients;

/// <summary>
/// HTTP-вызовы контроллера StaffOrders.
/// </summary>
public sealed class StaffOrdersClient(HttpClient client)
{
    private const string Route = "/api/staff/orders";

    public Task<HttpResponseMessage> GetAsync(string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Get, Route, correlationId);
    }

    public Task<HttpResponseMessage> GetAsync(Guid customer, Guid id, string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Get, $"{Route}/{customer}/{id}", correlationId);
    }

    public Task<HttpResponseMessage> UpdateStatusAsync(Guid customer, Guid id, ChangeOrderStatusRequest request, string? correlationId = null)
    {
        return OrdersHttpRequests.SendAsync(client, HttpMethod.Patch, $"{Route}/{customer}/{id}/status", correlationId, JsonContent.Create(request));
    }
}
