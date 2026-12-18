using System.Net;
using System.Net.Http.Json;
using BG.BegunOk.Orders.ApiClient;
using BG.BegunOk.Orders.ApiClient.Dto;
using Xunit;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет каталог сотрудника через общий HTTP-клиент.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class StaffCatalogControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Возвращает реляционную карточку с ценой и артикулом.
    /// </summary>
    [Fact]
    public async Task Get_ReturnsCatalogProductTest()
    {
        // Arrange
        using var http = fixture.CreateClient("employee", "orders.catalog.manage");
        var api = new OrdersApiClient(http);
        var dbApi = fixture.GetDbApi();
        var seed = dbApi.WithCatalogProduct();
        await dbApi.SaveAsync();

        // Act
        using var response = await api.StaffCatalog.GetAsync();

        // Assert
        response.EnsureSuccessStatusCode();
        var product = Assert.Single((await response.Content.ReadFromJsonAsync<StaffProductResponse[]>())!,
            item => item.Id == seed.Id);
        Assert.Equal(seed.Article, product.Article);
        Assert.Equal(seed.Price, product.Price);
    }

    /// <summary>
    /// Повтор создания возвращает прежнюю карточку и сохраняет запись для склада.
    /// </summary>
    [Fact]
    public async Task Create_ReusesProductOnIdenticalRetryTest()
    {
        // Arrange
        using var http = fixture.CreateClient("employee", "orders.catalog.manage");
        var api = new OrdersApiClient(http);
        var request = new CreateProductRequest(Guid.NewGuid().ToString("N"), "Яблочный сок", "Напитки", "1 л", 219);

        // Act
        using var response = await api.StaffCatalog.CreateAsync(request);
        using var retry = await api.StaffCatalog.CreateAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(HttpStatusCode.Created, retry.StatusCode);
        var product = (await response.Content.ReadFromJsonAsync<StaffProductResponse>())!;
        Assert.Equal(product, await retry.Content.ReadFromJsonAsync<StaffProductResponse>());
        Assert.True(product.WarehouseSyncPending);
        var publicCatalog = await api.Catalog.GetProductsAsync();
        Assert.Contains(publicCatalog!, item => item.Id == product.Id && item.Price == request.Price);
    }

    /// <summary>
    /// Обновляет цену и принимает идентичный повтор без новой версии.
    /// </summary>
    [Fact]
    public async Task Update_SavesPriceAndRejectsStaleChangeTest()
    {
        // Arrange
        using var http = fixture.CreateClient("employee", "orders.catalog.manage");
        var api = new OrdersApiClient(http);
        var dbApi = fixture.GetDbApi();
        var product = dbApi.WithCatalogProduct();
        await dbApi.SaveAsync();
        var request = new UpdateProductRequest(1, product.Name, product.Category, product.Size, 200);

        // Act
        using var response = await api.StaffCatalog.UpdateAsync(product.Id, request);
        using var retry = await api.StaffCatalog.UpdateAsync(product.Id, request);
        using var stale = await api.StaffCatalog.UpdateAsync(product.Id, request with { Price = 300 });

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, retry.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using var list = await api.StaffCatalog.GetAsync();
        var updated = Assert.Single((await list.Content.ReadFromJsonAsync<StaffProductResponse[]>())!,
            item => item.Id == product.Id);
        Assert.Equal(2, updated.Revision);
        Assert.Equal(200, updated.Price);
        Assert.True(updated.WarehouseSyncPending);
    }

    /// <summary>
    /// Дважды принимает удаление и скрывает карточку покупателей.
    /// </summary>
    [Fact]
    public async Task Delete_HidesProductAndAcceptsRetryTest()
    {
        // Arrange
        using var http = fixture.CreateClient("employee", "orders.catalog.manage");
        var api = new OrdersApiClient(http);
        var dbApi = fixture.GetDbApi();
        var product = dbApi.WithCatalogProduct();
        await dbApi.SaveAsync();

        // Act
        using var response = await api.StaffCatalog.DeleteAsync(product.Id, product.Revision);
        using var retry = await api.StaffCatalog.DeleteAsync(product.Id, product.Revision);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, retry.StatusCode);
        Assert.DoesNotContain((await api.Catalog.GetProductsAsync())!, item => item.Id == product.Id);
    }

    /// <summary>
    /// Ограничивает управление каталогом правом orders.catalog.manage.
    /// </summary>
    [Fact]
    public async Task Get_RejectsEmployeeWithoutPermissionTest()
    {
        // Arrange
        using var http = fixture.CreateClient("employee", "orders.manage");
        var api = new OrdersApiClient(http);

        // Act
        using var response = await api.StaffCatalog.GetAsync();

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
