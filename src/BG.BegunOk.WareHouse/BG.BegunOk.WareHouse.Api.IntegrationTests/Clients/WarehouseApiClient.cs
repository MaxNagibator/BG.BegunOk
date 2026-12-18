using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients;

/// <summary>
/// Объединяет клиенты HTTP-эндпоинтов склада.
/// </summary>
public sealed class WarehouseApiClient(HttpClient client)
{
    /// <summary>
    /// Товары склада.
    /// </summary>
    public ProductsClient Products { get; } = new(client);

    /// <summary>
    /// Синхронизация карточек каталога заказов.
    /// </summary>
    public CatalogSyncClient CatalogSync { get; } = new(client);

    /// <summary>
    /// Карточки поставщиков.
    /// </summary>
    public SuppliersClient Suppliers { get; } = new(client);

    /// <summary>
    /// Остатки склада.
    /// </summary>
    public InventoryClient Inventory { get; } = new(client);

    /// <summary>
    /// Журнал и регистрация складских движений.
    /// </summary>
    public SupplierMovementsClient SupplierMovements { get; } = new(client);

    /// <summary>
    /// Резервирование и списание товара.
    /// </summary>
    public AllocationsClient Allocations { get; } = new(client);

    /// <summary>
    /// Проверяет доступность API и базы данных.
    /// </summary>
    public Task<HttpResponseMessage> GetHealthAsync(string? correlationId = null)
    {
        return WarehouseHttpRequests.SendAsync(client, HttpMethod.Get, "/healthz", correlationId);
    }

    /// <summary>
    /// Загружает описание OpenAPI.
    /// </summary>
    public Task<string> GetOpenApiAsync(string? correlationId = null)
    {
        return WarehouseHttpRequests.GetStringAsync(client, "/swagger/v1/swagger.json", correlationId);
    }

    /// <summary>
    /// Загружает страницу Swagger UI.
    /// </summary>
    public Task<string> GetSwaggerUiAsync(string? correlationId = null)
    {
        return WarehouseHttpRequests.GetStringAsync(client, "/swagger/index.html", correlationId);
    }
}
