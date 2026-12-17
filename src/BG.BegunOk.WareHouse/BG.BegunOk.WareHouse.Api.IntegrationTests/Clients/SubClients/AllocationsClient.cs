using System.Net.Http.Json;
using BG.BegunOk.WareHouse.Api.Dto.Allocations;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

/// <summary>Резервирование и списание товара.</summary>
public sealed class AllocationsClient(HttpClient client)
{
    private const string Warehouse = "/api/warehouse";

    /// <summary>Возвращает активные резервы и списания.</summary>
    public async Task<StockMovementResponse[]> GetAllocationsAsync()
    {
        return await client.GetFromJsonAsync<StockMovementResponse[]>(Warehouse + "/allocations")
            ?? throw new InvalidOperationException("The API returned no response body for GetAllocationsAsync.");
    }

    /// <summary>Резервирует или списывает товары по запросу заказа.</summary>
    public Task<HttpResponseMessage> AllocateStockAsync(Guid customerId, Guid requestId, StockRequest request)
    {
        return client.PutAsJsonAsync($"/stock/{customerId}/{requestId}", request);
    }
}
