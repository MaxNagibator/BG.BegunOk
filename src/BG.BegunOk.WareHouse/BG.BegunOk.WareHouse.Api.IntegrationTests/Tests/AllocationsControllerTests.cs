using System.Net;
using BG.BegunOk.WareHouse.Api.Dto.Allocations;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>Проверяет резервирование и выдачу резервов.</summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class AllocationsControllerTests(WarehouseApiFixture fixture)
{
    /// <summary>Проверяет переход доступного товара в резерв.</summary>
    [Fact]
    public async Task PutAllocation_ReservesStock()
    {
        await fixture.Database.WithProduct(out var product, available: 5).SaveAsync();
        var request = new StockRequest(new Dictionary<string, int> { [product.Article] = 2 }, Checkout: false);
        using var response = await fixture.Api.Allocations.AllocateStockAsync(Guid.NewGuid(), Guid.NewGuid(), request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var balance = Assert.Single(await fixture.Api.Inventory.GetStockAsync(), item => item.ProductId == product.Article);
        Assert.Equal(3, balance.Available);
        Assert.Equal(2, balance.Reserved);
    }

    /// <summary>Проверяет выдачу позиций активного резерва.</summary>
    [Fact]
    public async Task GetAllocations_ReturnsActiveReservation()
    {
        await fixture.Database.WithProduct(out var product, available: 5)
            .WithReservation(product, 2, out var requestId)
            .SaveAsync();
        var allocations = await fixture.Api.Allocations.GetAllocationsAsync();
        var allocation = Assert.Single(allocations, item => item.RequestId == requestId);
        Assert.Equal("reserved", allocation.Status);
        Assert.Equal(2, allocation.Items[product.Article]);
    }
}
