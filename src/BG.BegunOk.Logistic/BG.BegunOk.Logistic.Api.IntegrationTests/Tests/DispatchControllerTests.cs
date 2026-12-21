using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BG.BegunOk.Logistic.Api.IntegrationTests.Clients;
using Xunit;

namespace BG.BegunOk.Logistic.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет переходы диспетчера и конкурентное взятие заявки курьером.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class DispatchControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Только один курьер забирает готовую заявку, и только он может её завершить.
    /// </summary>
    [Fact]
    public async Task Claim_ChoosesOneCourierAndOnlyOwnerCanCompleteTest()
    {
        // Arrange
        var customer = Guid.NewGuid();
        await fixture.Database.WithDelivery(customer, out var order).SaveAsync();
        using var managerHttp = fixture.CreateClient("employee", "logistic.manage");
        using var firstHttp = fixture.CreateClient("employee", "logistic.courier", Guid.NewGuid());
        using var secondHttp = fixture.CreateClient("employee", "logistic.courier", Guid.NewGuid());
        var manager = new DispatchClient(managerHttp);
        var first = new DispatchClient(firstHttp, courier: true);
        var second = new DispatchClient(secondHttp, courier: true);
        using var premature = await first.ApplyAsync(customer, order, "claim");
        using var start = await manager.ApplyAsync(customer, order, "start");
        using var ready = await manager.ApplyAsync(customer, order, "ready");

        // Act
        var responses = await Task.WhenAll(first.ApplyAsync(customer, order, "claim"),
            second.ApplyAsync(customer, order, "claim"));
        using var claimA = responses[0];
        using var claimB = responses[1];
        var owner = claimA.IsSuccessStatusCode ? first : second;
        var other = claimA.IsSuccessStatusCode ? second : first;
        using var forbidden = await other.ApplyAsync(customer, order, "complete");
        using var completed = await owner.ApplyAsync(customer, order, "complete");
        using var retry = await owner.ApplyAsync(customer, order, "complete");

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, premature.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, start.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, ready.StatusCode);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(HttpStatusCode.Conflict, forbidden.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, completed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, retry.StatusCode);
        using var queue = await owner.GetAsync();
        queue.EnsureSuccessStatusCode();
        var rows = await queue.Content.ReadFromJsonAsync<JsonElement>();
        var delivery = Assert.Single(rows.EnumerateArray(), row => row.GetProperty("orderId").GetGuid() == order);
        Assert.Equal("delivered", delivery.GetProperty("status").GetString());
        Assert.NotEqual(default, delivery.GetProperty("deliveredAt").GetDateTimeOffset());
        using var otherQueue = await other.GetAsync();
        var otherRows = await otherQueue.Content.ReadFromJsonAsync<JsonElement>();
        Assert.DoesNotContain(otherRows.EnumerateArray(), row => row.GetProperty("orderId").GetGuid() == order);
    }

    /// <summary>
    /// Диспетчер может назначить только действующего курьера.
    /// </summary>
    [Fact]
    public async Task Assign_ValidatesCourierAndShowsAssignmentTest()
    {
        // Arrange
        var customer = Guid.NewGuid();
        await fixture.Database.WithDelivery(customer, out var order).SaveAsync();
        using var managerHttp = fixture.CreateClient("employee", "logistic.manage");
        using var courierHttp = fixture.CreateClient("employee", "logistic.courier", CourierDirectoryHandler.CourierId);
        var manager = new DispatchClient(managerHttp);
        var courier = new DispatchClient(courierHttp, courier: true);
        using var start = await manager.ApplyAsync(customer, order, "start");
        using var ready = await manager.ApplyAsync(customer, order, "ready");

        // Act
        using var invalid = await manager.AssignAsync(customer, order, Guid.NewGuid());
        using var assigned = await manager.AssignAsync(customer, order, CourierDirectoryHandler.CourierId);
        using var queue = await courier.GetAsync();

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, assigned.StatusCode);
        queue.EnsureSuccessStatusCode();
        var rows = await queue.Content.ReadFromJsonAsync<JsonElement>();
        var delivery = Assert.Single(rows.EnumerateArray(), row => row.GetProperty("orderId").GetGuid() == order);
        Assert.Equal("assigned", delivery.GetProperty("status").GetString());
        Assert.Equal(CourierDirectoryHandler.CourierId, delivery.GetProperty("courierId").GetGuid());
    }
}
