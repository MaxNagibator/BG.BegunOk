using BG.BegunOk.Orders.ApiClient.Dto;
using System.Net;
using System.Net.Http.Json;
using BG.BegunOk.Orders.ApiClient;
using Xunit;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Tests;

/// <summary>
/// Позитивные HTTP-сценарии контроллера CustomerOrders.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class CustomerOrdersControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Возвращает заказы покупателя.
    /// </summary>
    [Fact]
    public async Task Get_ReturnsCustomerOrdersTest()
    {
        // Arrange
        using var http = fixture.CreateClient("customer");
        var api = new OrdersApiClient(http).CustomerOrders;
        var dbApi = fixture.GetDbApi();
        var id = dbApi.WithOrder(fixture.UserId).Id;
        await dbApi.SaveAsync();

        // Act
        using var response = await api.GetAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains((await response.Content.ReadFromJsonAsync<OrderResponse[]>())!, item => item.Id == id);
    }

    /// <summary>
    /// Возвращает свой заказ по ID.
    /// </summary>
    [Fact]
    public async Task GetById_ReturnsCustomerOrderTest()
    {
        // Arrange
        using var http = fixture.CreateClient("customer");
        var api = new OrdersApiClient(http).CustomerOrders;
        var dbApi = fixture.GetDbApi();
        var id = dbApi.WithOrder(fixture.UserId).Id;
        await dbApi.SaveAsync();

        // Act
        using var response = await api.GetAsync(id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(id, (await response.Content.ReadFromJsonAsync<OrderResponse>())!.Id);
    }

    /// <summary>
    /// Создаёт заказ после списания.
    /// </summary>
    [Fact]
    public async Task Checkout_CreatesOrderTest()
    {
        // Arrange
        using var http = fixture.CreateClient("customer");
        var api = new OrdersApiClient(http).CustomerOrders;
        var id = Guid.NewGuid();
        var request = new CheckoutRequest(id, "Улица Садовая, 15", [new CartLineRequest("milk", 1)], "mock");

        // Act
        using var response = await api.CheckoutAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(id, (await response.Content.ReadFromJsonAsync<OrderResponse>())!.Id);
    }

    /// <summary>
    /// Сохраняет историческую цену при повторе оформления после правки каталога.
    /// </summary>
    [Fact]
    public async Task Checkout_RetryKeepsOriginalPriceTest()
    {
        // Arrange
        using var customer = fixture.CreateClient("customer");
        using var employee = fixture.CreateClient("employee", "orders.catalog.manage");
        var api = new OrdersApiClient(customer).CustomerOrders;
        var catalog = new OrdersApiClient(employee).StaffCatalog;
        var dbApi = fixture.GetDbApi();
        var product = dbApi.WithCatalogProduct();
        await dbApi.SaveAsync();
        var request = new CheckoutRequest(Guid.NewGuid(), "Улица Садовая, 15", [new CartLineRequest(product.Id, 1)], "mock");

        // Act
        using var original = await api.CheckoutAsync(request);
        using var changed = await catalog.UpdateAsync(product.Id,
            new UpdateProductRequest(product.Revision, product.Name, product.Category, product.Size, 200));
        using var retry = await api.CheckoutAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, original.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        var order = (await retry.Content.ReadFromJsonAsync<OrderResponse>())!;
        Assert.Equal(product.Price, Assert.Single(order.Items).UnitPrice);
    }

    /// <summary>
    /// Принимает резерв корзины.
    /// </summary>
    [Fact]
    public async Task Reserve_ReturnsNoContentTest()
    {
        // Arrange
        using var http = fixture.CreateClient("customer");
        var api = new OrdersApiClient(http).CustomerOrders;
        var request = new CheckoutRequest(Guid.NewGuid(), "Улица Садовая, 15", [new CartLineRequest("milk", 1)], "mock");

        // Act
        using var response = await api.ReserveAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
