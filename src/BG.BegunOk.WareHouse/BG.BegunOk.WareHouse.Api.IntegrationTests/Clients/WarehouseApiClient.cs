using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.SubClients;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients;

/// <summary>Объединяет клиенты HTTP-эндпоинтов склада.</summary>
public sealed class WarehouseApiClient(HttpClient client)
{
    /// <summary>Товары склада.</summary>
    public ProductsClient Products { get; } = new(client);

    /// <summary>Карточки поставщиков.</summary>
    public SuppliersClient Suppliers { get; } = new(client);

    /// <summary>Остатки склада.</summary>
    public InventoryClient Inventory { get; } = new(client);

    /// <summary>Журнал и регистрация складских движений.</summary>
    public SupplierMovementsClient SupplierMovements { get; } = new(client);

    /// <summary>Резервирование и списание товара.</summary>
    public AllocationsClient Allocations { get; } = new(client);

    /// <summary>Проверяет доступность API и базы данных.</summary>
    public Task<HttpResponseMessage> GetHealthAsync()
    {
        return client.GetAsync("/healthz");
    }

    /// <summary>Загружает описание OpenAPI.</summary>
    public Task<string> GetOpenApiAsync()
    {
        return client.GetStringAsync("/swagger/v1/swagger.json");
    }

    /// <summary>Загружает страницу Swagger UI.</summary>
    public Task<string> GetSwaggerUiAsync()
    {
        return client.GetStringAsync("/swagger/index.html");
    }
}
