using System.Net.Http.Json;
using BG.BegunOk.WareHouse.Api.Dto.Inventory;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

/// <summary>Остатки склада.</summary>
public sealed class InventoryClient(HttpClient client)
{
    private const string Warehouse = "/api/warehouse";

    /// <summary>Возвращает доступные, зарезервированные и списанные количества.</summary>
    public async Task<StockBalanceResponse[]> GetStockAsync()
    {
        return await client.GetFromJsonAsync<StockBalanceResponse[]>(Warehouse + "/stock")
            ?? throw new InvalidOperationException("The API returned no response body for GetStockAsync.");
    }
}
