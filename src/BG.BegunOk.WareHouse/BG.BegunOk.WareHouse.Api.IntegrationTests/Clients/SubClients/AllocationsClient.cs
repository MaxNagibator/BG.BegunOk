using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;
using System.Net.Http.Json;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

/// <summary>
/// Резервирование и списание товара.
/// </summary>
public sealed class AllocationsClient(HttpClient client)
{
    private const string Warehouse = "/api/warehouse";

    /// <summary>
    /// Возвращает активные резервы и списания.
    /// </summary>
    public async Task<StockMovementResponse[]> GetAllocationsAsync(string? correlationId = null)
    {
        return await WarehouseHttpRequests.GetJsonAsync<StockMovementResponse[]>(client, Warehouse + "/allocations", correlationId)
            ?? throw new InvalidOperationException("The API returned no response body for GetAllocationsAsync.");
    }

    /// <summary>
    /// Резервирует или списывает товары по запросу заказа.
    /// </summary>
    public Task<HttpResponseMessage> AllocateStockAsync(Guid customerId, Guid requestId, AllocationRequest request, string? correlationId = null)
    {
        return WarehouseHttpRequests.SendAsync(client, HttpMethod.Put, $"/stock/{customerId}/{requestId}", correlationId, JsonContent.Create(request));
    }
}
