using System.Net.Http.Json;
using BG.BegunOk.WareHouse.Api.Dto.Products;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

/// <summary>Товары склада.</summary>
public sealed class ProductsClient(HttpClient client)
{
    private const string Warehouse = "/api/warehouse";

    /// <summary>Создаёт карточку товара.</summary>
    public async Task<HttpResponseMessage> CreateProductAsync(ProductCardRequest body, string? correlationId = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Warehouse + "/products")
        {
            Content = JsonContent.Create(body)
        };
        if (correlationId is not null)
            request.Headers.Add(RequestLoggingMiddleware.CorrelationHeader, correlationId);

        return await client.SendAsync(request);
    }

    /// <summary>Возвращает активные карточки товаров.</summary>
    public async Task<ProductResponse[]> GetProductsAsync()
    {
        return await client.GetFromJsonAsync<ProductResponse[]>(Warehouse + "/products")
            ?? throw new InvalidOperationException("The API returned no response body for GetProductsAsync.");
    }

    /// <summary>Обновляет карточку по идентификатору.</summary>
    public Task<HttpResponseMessage> UpdateProductAsync(UpdateProductRequest request)
    {
        return client.PutAsJsonAsync(Warehouse + "/products", request);
    }

    /// <summary>Удаляет карточку товара.</summary>
    public Task<HttpResponseMessage> DeleteProductAsync(Guid id)
    {
        return client.DeleteAsync($"{Warehouse}/products/{id}");
    }
}
