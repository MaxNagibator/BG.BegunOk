using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BG.BegunOk.Logistic.Api.IntegrationTests.Clients;
using Xunit;

namespace BG.BegunOk.Logistic.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет доступ к геопозиции в рамках активного заказа.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class TrackingControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Точка привязана к покупателю, а настройки склада доступны диспетчеру.
    /// </summary>
    [Fact]
    public async Task DestinationsAndWarehouse_KeepPermissionsSeparatedTest()
    {
        // Arrange
        var order = Guid.NewGuid();
        var point = new { latitude = 56.48, longitude = 84.95 };
        using var customer = fixture.CreateClient("customer", userId: Guid.NewGuid());
        using var otherCustomer = fixture.CreateClient("customer", userId: Guid.NewGuid());
        using var dispatcher = fixture.CreateClient("employee", "logistic.manage");
        var destination = $"/api/logistic/customer/{order}/destination";
        const string warehousePath = "/api/logistic/dispatch/warehouse";
        var warehouse = new { name = "Склад", point };

        // Act
        using var saved = await customer.PutAsJsonAsync(destination, point);
        using var retry = await customer.PutAsJsonAsync(destination, point);
        using var conflict = await customer.PutAsJsonAsync(destination, new { latitude = 57.0, longitude = 84.95 });
        using var other = await otherCustomer.PutAsJsonAsync(destination, point);
        using var rejected = await customer.PutAsJsonAsync(warehousePath, warehouse);
        using var updated = await dispatcher.PutAsJsonAsync(warehousePath, warehouse);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, retry.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, other.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, rejected.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
    }

    /// <summary>
    /// Позицию видят владелец активного заказа и диспетчер.
    /// </summary>
    [Fact]
    public async Task Tracking_RestrictsPositionToActiveOrderTest()
    {
        // Arrange
        var customer = Guid.NewGuid();
        var courier = Guid.NewGuid();
        await fixture.Database.WithDelivery(customer, out var order).SaveAsync();
        using var pickerHttp = fixture.CreateClient("employee", "logistic.picker", CourierDirectoryHandler.PickerId);
        using var courierHttp = fixture.CreateClient("employee", "logistic.courier", courier);
        using var ownerHttp = fixture.CreateClient("customer", userId: customer);
        using var strangerHttp = fixture.CreateClient("customer", userId: Guid.NewGuid());
        using var managerHttp = fixture.CreateClient("employee", "logistic.manage");
        var picker = new PickingClient(pickerHttp);
        var dispatch = new DispatchClient(courierHttp, courier: true);
        using var ready = await picker.ReadyAsync(customer, order);
        using var claimed = await dispatch.ApplyAsync(customer, order, "claim");
        using var sent = await courierHttp.PutAsJsonAsync("/api/logistic/courier/position?manual=true",
            new { latitude = 56.48, longitude = 84.95 });

        // Act
        var path = $"/api/logistic/customer/{order}/tracking";
        using var owner = await ownerHttp.GetAsync(path);
        using var stranger = await strangerHttp.GetAsync(path);
        using var manager = await managerHttp.GetAsync($"/api/logistic/dispatch/{customer}/{order}/tracking");
        using var pickup = await courierHttp.PutAsync($"/api/logistic/courier/{customer}/{order}/pickup", null);
        using var completed = await dispatch.ApplyAsync(customer, order, "complete");
        using var closed = await ownerHttp.GetAsync(path);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, ready.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, claimed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, sent.StatusCode);
        Assert.Equal(HttpStatusCode.OK, owner.StatusCode);
        Assert.Equal(HttpStatusCode.OK, manager.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, stranger.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, pickup.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, completed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, closed.StatusCode);
        var data = await owner.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(56.48, data.GetProperty("courier").GetProperty("latitude").GetDouble());
        Assert.True(owner.Headers.CacheControl?.NoStore);
    }
}
