using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BG.BegunOk.Logistic.Api.IntegrationTests.Clients;
using Xunit;

namespace BG.BegunOk.Logistic.Api.IntegrationTests.Tests;

/// <summary>
/// Позитивные HTTP-сценарии контроллера Deliveries.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class DeliveriesControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Принимает заявку из сервиса заказов.
    /// </summary>
    [Fact]
    public async Task Put_AcceptsDeliveryTest()
    {
        using var http = fixture.CreateClient("employee", "orders.manage");
        var api = new DeliveriesClient(http);
        var orderId = Guid.NewGuid();
        using var response = await api.PutAsync(fixture.UserId, orderId);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var created = await api.GetAsync(fixture.UserId, orderId);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
    }

    /// <summary>
    /// Возвращает заявки в списке.
    /// </summary>
    [Fact]
    public async Task Get_ReturnsDeliveriesTest()
    {
        using var http = fixture.CreateClient("employee", "orders.manage");
        var api = new DeliveriesClient(http);
        await fixture.Database.WithDelivery(fixture.UserId, out var orderId).SaveAsync();
        using var response = await api.GetAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rows = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(rows.EnumerateArray(), row => row.GetProperty("orderId").GetGuid() == orderId);
    }

    /// <summary>
    /// Возвращает конкретную заявку.
    /// </summary>
    [Fact]
    public async Task GetById_ReturnsDeliveryTest()
    {
        using var http = fixture.CreateClient("employee", "orders.manage");
        var api = new DeliveriesClient(http);
        await fixture.Database.WithDelivery(fixture.UserId, out var orderId).SaveAsync();
        using var response = await api.GetAsync(fixture.UserId, orderId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(orderId, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orderId").GetGuid());
    }
}
