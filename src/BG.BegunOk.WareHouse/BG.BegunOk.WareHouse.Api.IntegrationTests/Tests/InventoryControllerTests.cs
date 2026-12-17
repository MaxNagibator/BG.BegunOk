using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>Проверяет выдачу складских остатков.</summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class InventoryControllerTests(WarehouseApiFixture fixture)
{
    /// <summary>Проверяет выдачу доступного остатка.</summary>
    [Fact]
    public async Task GetStock_ReturnsAvailableQuantity()
    {
        await fixture.Database.WithProduct(out var product, available: 5).SaveAsync();
        Assert.Equal(5, Assert.Single(await fixture.Api.Inventory.GetStockAsync(), item => item.ProductId == product.Article).Available);
    }
}
