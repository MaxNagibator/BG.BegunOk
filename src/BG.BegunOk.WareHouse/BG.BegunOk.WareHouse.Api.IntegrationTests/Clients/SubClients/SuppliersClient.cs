using System.Net.Http.Json;
using BG.BegunOk.WareHouse.Api.Dto.Suppliers;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

/// <summary>Карточки поставщиков.</summary>
public sealed class SuppliersClient(HttpClient client)
{
    private const string Warehouse = "/api/warehouse";

    /// <summary>Создаёт карточку поставщика.</summary>
    public Task<HttpResponseMessage> CreateSupplierAsync(SupplierCardRequest request)
    {
        return client.PostAsJsonAsync(Warehouse + "/suppliers", request);
    }

    /// <summary>Возвращает список поставщиков.</summary>
    public async Task<SupplierResponse[]> GetSuppliersAsync()
    {
        return await client.GetFromJsonAsync<SupplierResponse[]>(Warehouse + "/suppliers")
            ?? throw new InvalidOperationException("The API returned no response body for GetSuppliersAsync.");
    }

    /// <summary>Обновляет контактные данные поставщика.</summary>
    public Task<HttpResponseMessage> UpdateSupplierAsync(Guid id, SupplierCardRequest request)
    {
        return client.PutAsJsonAsync($"{Warehouse}/suppliers/{id}", request);
    }

    /// <summary>Удаляет поставщика.</summary>
    public Task<HttpResponseMessage> DeleteSupplierAsync(Guid id)
    {
        return client.DeleteAsync($"{Warehouse}/suppliers/{id}");
    }
}
