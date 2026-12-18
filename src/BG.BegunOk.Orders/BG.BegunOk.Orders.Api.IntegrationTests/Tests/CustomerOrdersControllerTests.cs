using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BG.BegunOk.Orders.Api.IntegrationTests.Clients;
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
        using var http = fixture.CreateClient("customer");
        var api = new CustomerOrdersClient(http);
        await fixture.Database.WithOrder(fixture.UserId, out var id).SaveAsync();
        using var response = await api.GetAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains((await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
    }

    /// <summary>
    /// Возвращает свой заказ по ID.
    /// </summary>
    [Fact]
    public async Task GetById_ReturnsCustomerOrderTest()
    {
        using var http = fixture.CreateClient("customer");
        var api = new CustomerOrdersClient(http);
        await fixture.Database.WithOrder(fixture.UserId, out var id).SaveAsync();
        using var response = await api.GetAsync(id);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(id, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
    }

    /// <summary>
    /// Создаёт заказ после списания.
    /// </summary>
    [Fact]
    public async Task Checkout_CreatesOrderTest()
    {
        using var http = fixture.CreateClient("customer");
        var api = new CustomerOrdersClient(http);
        var id = Guid.NewGuid();
        using var response = await api.CheckoutAsync(id);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(id, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
    }

    /// <summary>
    /// Принимает резерв корзины.
    /// </summary>
    [Fact]
    public async Task Reserve_ReturnsNoContentTest()
    {
        using var http = fixture.CreateClient("customer");
        var api = new CustomerOrdersClient(http);
        using var response = await api.ReserveAsync(Guid.NewGuid());
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
