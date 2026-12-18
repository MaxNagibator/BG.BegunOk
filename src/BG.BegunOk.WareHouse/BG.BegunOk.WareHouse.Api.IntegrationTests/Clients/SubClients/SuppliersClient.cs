using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;
using System.Net.Http.Json;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

/// <summary>
/// Карточки поставщиков.
/// </summary>
public sealed class SuppliersClient(HttpClient client)
{
    private const string Warehouse = "/api/warehouse";

    /// <summary>
    /// Создаёт карточку поставщика.
    /// </summary>
    public Task<HttpResponseMessage> CreateSupplierAsync(SupplierRequest request, string? correlationId = null)
    {
        return WarehouseHttpRequests.SendAsync(client, HttpMethod.Post, Warehouse + "/suppliers", correlationId, JsonContent.Create(request));
    }

    /// <summary>
    /// Возвращает список поставщиков.
    /// </summary>
    public async Task<SupplierResponse[]> GetSuppliersAsync(string? correlationId = null)
    {
        return await WarehouseHttpRequests.GetJsonAsync<SupplierResponse[]>(client, Warehouse + "/suppliers", correlationId)
            ?? throw new InvalidOperationException("The API returned no response body for GetSuppliersAsync.");
    }

    /// <summary>
    /// Обновляет контактные данные поставщика.
    /// </summary>
    public Task<HttpResponseMessage> UpdateSupplierAsync(Guid id, SupplierRequest request, string? correlationId = null)
    {
        return WarehouseHttpRequests.SendAsync(client, HttpMethod.Put, $"{Warehouse}/suppliers/{id}", correlationId, JsonContent.Create(request));
    }

    /// <summary>
    /// Удаляет поставщика.
    /// </summary>
    public Task<HttpResponseMessage> DeleteSupplierAsync(Guid id, string? correlationId = null)
    {
        return WarehouseHttpRequests.SendAsync(client, HttpMethod.Delete, $"{Warehouse}/suppliers/{id}", correlationId);
    }
}
