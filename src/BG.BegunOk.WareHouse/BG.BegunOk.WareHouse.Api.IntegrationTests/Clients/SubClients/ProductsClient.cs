using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;
using System.Net.Http.Json;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

/// <summary>
/// Товары склада.
/// </summary>
public sealed class ProductsClient(HttpClient client)
{
    private const string Warehouse = "/api/warehouse";

    /// <summary>
    /// Создаёт карточку товара.
    /// </summary>
    public Task<HttpResponseMessage> CreateProductAsync(CreateProductRequest body, string? correlationId = null)
    {
        return WarehouseHttpRequests.SendAsync(client, HttpMethod.Post, Warehouse + "/products", correlationId, JsonContent.Create(body));
    }

    /// <summary>
    /// Возвращает активные карточки товаров.
    /// </summary>
    public async Task<ProductResponse[]> GetProductsAsync(string? correlationId = null)
    {
        return await WarehouseHttpRequests.GetJsonAsync<ProductResponse[]>(client, Warehouse + "/products", correlationId)
            ?? throw new InvalidOperationException("The API returned no response body for GetProductsAsync.");
    }

    /// <summary>
    /// Обновляет карточку по идентификатору.
    /// </summary>
    public Task<HttpResponseMessage> UpdateProductAsync(UpdateProductRequest request, string? correlationId = null)
    {
        return WarehouseHttpRequests.SendAsync(client, HttpMethod.Put, Warehouse + "/products", correlationId, JsonContent.Create(request));
    }

    /// <summary>
    /// Удаляет карточку товара.
    /// </summary>
    public Task<HttpResponseMessage> DeleteProductAsync(Guid id, string? correlationId = null)
    {
        return WarehouseHttpRequests.SendAsync(client, HttpMethod.Delete, $"{Warehouse}/products/{id}", correlationId);
    }
}
