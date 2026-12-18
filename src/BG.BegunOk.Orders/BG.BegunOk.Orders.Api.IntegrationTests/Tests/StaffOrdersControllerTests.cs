using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
        using var http = fixture.CreateClient("employee", "orders.manage");
        var api = new StaffOrdersClient(http);
        await fixture.Database.WithOrder(fixture.UserId, out _).SaveAsync();
        using var response = await api.GetAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty((await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray());
    }

    /// <summary>
    /// Возвращает конкретный заказ сотруднику.
    /// </summary>
    [Fact]
    public async Task GetById_ReturnsOrderTest()
    {
        using var http = fixture.CreateClient("employee", "orders.manage");
        var api = new StaffOrdersClient(http);
        await fixture.Database.WithOrder(fixture.UserId, out var id).SaveAsync();
        using var response = await api.GetAsync(fixture.UserId, id);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// Сохраняет новый статус заказа.
    /// </summary>
    [Fact]
    public async Task PatchStatus_UpdatesOrderTest()
    {
        using var http = fixture.CreateClient("employee", "orders.manage");
        var api = new StaffOrdersClient(http);
        await fixture.Database.WithOrder(fixture.UserId, out var id).SaveAsync();
        using var response = await api.UpdateStatusAsync(fixture.UserId, id, "assembling");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("assembling", body.GetProperty("order").GetProperty("status").GetString());
    }
}
