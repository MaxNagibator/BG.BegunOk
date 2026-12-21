using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BG.BegunOk.Logistic.Api.IntegrationTests.Clients;
using Xunit;

namespace BG.BegunOk.Logistic.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет очередь сборки, права и передачу готового заказа курьерам.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class PickingControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Сборщик видит заказ, отмечает готовность и открывает его курьерам.
    /// </summary>
    [Fact]
    public async Task Ready_MovesOrderFromPickingToCourierQueueTest()
    {
        // Arrange
        var customer = Guid.NewGuid();
        await fixture.Database.WithDelivery(customer, out var order).SaveAsync();
        using var pickerHttp = fixture.CreateClient("employee", "logistic.picker", CourierDirectoryHandler.PickerId);
        using var otherPickerHttp = fixture.CreateClient("employee", "logistic.picker", Guid.NewGuid());
        using var courierHttp = fixture.CreateClient("employee", "logistic.courier", Guid.NewGuid());
        var picker = new PickingClient(pickerHttp);
        var otherPicker = new PickingClient(otherPickerHttp);
        var courier = new DispatchClient(courierHttp, courier: true);
        using var before = await picker.GetAsync();
        using var otherBefore = await otherPicker.GetAsync();

        // Act
        using var marked = await picker.ReadyAsync(customer, order);
        using var repeated = await picker.ReadyAsync(customer, order);
        using var conflict = await otherPicker.ReadyAsync(customer, order);
        using var picking = await picker.GetAsync();
        using var available = await courier.GetAsync();

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, marked.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, repeated.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        var pending = Assert.Single(await ReadRowsAsync(before), item => IsOrder(item, order));
        Assert.True(pending.GetProperty("items").GetArrayLength() > 0);
        Assert.False(pending.TryGetProperty("address", out _));
        Assert.DoesNotContain(await ReadRowsAsync(otherBefore), item => IsOrder(item, order));
        Assert.DoesNotContain(await ReadRowsAsync(picking), item => IsOrder(item, order));
        var ready = Assert.Single(await ReadRowsAsync(available), item => IsOrder(item, order));
        Assert.Equal("ready", ready.GetProperty("status").GetString());
        using var claimed = await courier.ApplyAsync(customer, order, "claim");
        using var completed = await courier.ApplyAsync(customer, order, "complete");
        Assert.Equal(HttpStatusCode.NoContent, claimed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, completed.StatusCode);
    }

    /// <summary>
    /// Право курьера не открывает очередь сборки и изменение готовности.
    /// </summary>
    [Fact]
    public async Task PickerRoutes_RejectCourierTest()
    {
        // Arrange
        using var http = fixture.CreateClient("employee", "logistic.courier");
        var api = new PickingClient(http);

        // Act
        using var read = await api.GetAsync();
        using var change = await api.ReadyAsync(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, change.StatusCode);
    }

    private static async Task<JsonElement.ArrayEnumerator> ReadRowsAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray();
    }

    private static bool IsOrder(JsonElement item, Guid orderId)
    {
        return item.GetProperty("orderId").GetGuid() == orderId;
    }
}
