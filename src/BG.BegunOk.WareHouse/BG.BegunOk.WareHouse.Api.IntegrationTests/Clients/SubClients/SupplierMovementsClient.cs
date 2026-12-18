using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;
using System.Net.Http.Json;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

/// <summary>
/// Журнал и регистрация складских движений.
/// </summary>
public sealed class SupplierMovementsClient(HttpClient client)
{
    private const string Warehouse = "/api/warehouse";

    /// <summary>
    /// Возвращает журнал движений.
    /// </summary>
    public async Task<SupplierMovementResponse[]> GetSupplierMovementsAsync(string? correlationId = null)
    {
        return await WarehouseHttpRequests.GetJsonAsync<SupplierMovementResponse[]>(client, Warehouse + "/supplier-movements", correlationId)
            ?? throw new InvalidOperationException("The API returned no response body for GetSupplierMovementsAsync.");
    }

    /// <summary>
    /// Регистрирует складское движение.
    /// </summary>
    public Task<HttpResponseMessage> CreateSupplierMovementAsync(SupplierMovementRequest request, string? correlationId = null)
    {
        return WarehouseHttpRequests.SendAsync(client, HttpMethod.Post, Warehouse + "/supplier-movements", correlationId, JsonContent.Create(request));
    }
}
