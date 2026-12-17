using System.Net.Http.Json;
using BG.BegunOk.WareHouse.Api.Dto.SupplierMovements;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

/// <summary>Журнал и регистрация складских движений.</summary>
public sealed class SupplierMovementsClient(HttpClient client)
{
    private const string Warehouse = "/api/warehouse";

    /// <summary>Возвращает журнал движений.</summary>
    public async Task<SupplierMovementResponse[]> GetSupplierMovementsAsync()
    {
        return await client.GetFromJsonAsync<SupplierMovementResponse[]>(Warehouse + "/supplier-movements")
            ?? throw new InvalidOperationException("The API returned no response body for GetSupplierMovementsAsync.");
    }

    /// <summary>Регистрирует складское движение.</summary>
    public Task<HttpResponseMessage> CreateSupplierMovementAsync(SupplierOperationRequest request)
    {
        return client.PostAsJsonAsync(Warehouse + "/supplier-movements", request);
    }
}
