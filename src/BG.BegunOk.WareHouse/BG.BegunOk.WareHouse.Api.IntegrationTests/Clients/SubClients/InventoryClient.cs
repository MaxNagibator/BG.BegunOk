using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

/// <summary>
/// Остатки склада.
/// </summary>
public sealed class InventoryClient(HttpClient client)
{
    private const string Warehouse = "/api/warehouse";

    /// <summary>
    /// Возвращает доступные, зарезервированные и списанные количества.
    /// </summary>
    public async Task<StockBalanceResponse[]> GetStockAsync(string? correlationId = null)
    {
        return await WarehouseHttpRequests.GetJsonAsync<StockBalanceResponse[]>(client, Warehouse + "/stock", correlationId)
            ?? throw new InvalidOperationException("The API returned no response body for GetStockAsync.");
    }
}
