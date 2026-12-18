using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет выдачу складских остатков.
/// </summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class InventoryControllerTests(WarehouseApiFixture fixture)
{
    /// <summary>
    /// Проверяет выдачу доступного остатка.
    /// </summary>
    [Fact]
    public async Task GetStock_ReturnsAvailableQuantityTest()
    {
        // Arrange
        var dbApi = fixture.GetDbApi();
        var product = dbApi.WithProduct(available: 5);
        await dbApi.SaveAsync();

        // Act
        var result = await fixture.Api.Inventory.GetStockAsync();

        // Assert
        Assert.Equal(5, Assert.Single(result, item => item.ProductId == product.Article).Available);
    }
}
