using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;
using System.Net;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет резервирование и выдачу резервов.
/// </summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class AllocationsControllerTests(WarehouseApiFixture fixture)
{
    /// <summary>
    /// Проверяет переход доступного товара в резерв.
    /// </summary>
    [Fact]
    public async Task PutAllocation_ReservesStockTest()
    {
        // Arrange
        var dbApi = fixture.GetDbApi();
        var product = dbApi.WithProduct(available: 5);
        await dbApi.SaveAsync();
        var request = new AllocationRequest(new Dictionary<string, int> { [product.Article] = 2 }, Checkout: false);

        // Act
        using var response = await fixture.Api.Allocations.AllocateStockAsync(Guid.NewGuid(), Guid.NewGuid(), request);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var balance = Assert.Single(await fixture.Api.Inventory.GetStockAsync(), item => item.ProductId == product.Article);
        Assert.Equal(3, balance.Available);
        Assert.Equal(2, balance.Reserved);
    }

    /// <summary>
    /// Проверяет выдачу позиций активного резерва.
    /// </summary>
    [Fact]
    public async Task GetAllocations_ReturnsActiveReservationTest()
    {
        // Arrange
        var dbApi = fixture.GetDbApi();
        var product = dbApi.WithProduct(available: 5);
        var requestId = dbApi.WithReservation(product, 2).RequestId;
        await dbApi.SaveAsync();

        // Act
        var allocations = await fixture.Api.Allocations.GetAllocationsAsync();
        var allocation = Assert.Single(allocations, item => item.RequestId == requestId);

        // Assert
        Assert.Equal("reserved", allocation.Status);
        Assert.Equal(2, allocation.Items[product.Article]);
    }
}
