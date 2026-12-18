using BG.BegunOk.Orders.Api.IntegrationTests.Clients.Dto;
using System.Net;
using System.Net.Http.Json;
using BG.BegunOk.Orders.Api.IntegrationTests.Clients;
using Xunit;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Tests;

/// <summary>
/// Позитивные HTTP-сценарии контроллера StaffOrders.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class StaffOrdersControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Возвращает заказы в представлении сотрудника.
    /// </summary>
    [Fact]
    public async Task Get_ReturnsAllOrdersTest()
    {
        // Arrange
        using var http = fixture.CreateClient("employee", "orders.manage");
        var api = new OrdersApiClient(http).StaffOrders;
        var dbApi = fixture.GetDbApi();
        var order = dbApi.WithOrder(fixture.UserId);
        await dbApi.SaveAsync();

        // Act
        using var response = await api.GetAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains((await response.Content.ReadFromJsonAsync<StaffOrderResponse[]>())!, item => item.Order.Id == order.Id);
    }

    /// <summary>
    /// Возвращает конкретный заказ сотруднику.
    /// </summary>
    [Fact]
    public async Task GetById_ReturnsOrderTest()
    {
        // Arrange
        using var http = fixture.CreateClient("employee", "orders.manage");
        var api = new OrdersApiClient(http).StaffOrders;
        var dbApi = fixture.GetDbApi();
        var id = dbApi.WithOrder(fixture.UserId).Id;
        await dbApi.SaveAsync();

        // Act
        using var response = await api.GetAsync(fixture.UserId, id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(id, (await response.Content.ReadFromJsonAsync<StaffOrderResponse>())!.Order.Id);
    }

    /// <summary>
    /// Сохраняет новый статус заказа.
    /// </summary>
    [Fact]
    public async Task PatchStatus_UpdatesOrderTest()
    {
        // Arrange
        using var http = fixture.CreateClient("employee", "orders.manage");
        var api = new OrdersApiClient(http).StaffOrders;
        var dbApi = fixture.GetDbApi();
        var id = dbApi.WithOrder(fixture.UserId).Id;
        await dbApi.SaveAsync();
        var request = new ChangeOrderStatusRequest("assembling");

        // Act
        using var response = await api.UpdateStatusAsync(fixture.UserId, id, request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<StaffOrderResponse>();
        Assert.Equal("assembling", body!.Order.Status);
    }
}
