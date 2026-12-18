using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;
using System.Net;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет регистрацию и выдачу движений.
/// </summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class SupplierMovementsControllerTests(WarehouseApiFixture fixture)
{
    /// <summary>
    /// Проверяет увеличение остатка после поступления.
    /// </summary>
    [Fact]
    public async Task PostSupplierMovement_ReceivesStockTest()
    {
        // Arrange
        var dbApi = fixture.GetDbApi();
        var product = dbApi.WithProduct();
        var supplier = dbApi.WithSupplier();
        await dbApi.SaveAsync();

        // Act
        using var response = await fixture.Api.SupplierMovements.CreateSupplierMovementAsync(
            new SupplierMovementRequest(supplier.Id, product.Article, 5, "inbound"));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(5, Assert.Single(await fixture.Api.Inventory.GetStockAsync(), item => item.ProductId == product.Article).Available);
    }

    /// <summary>
    /// Проверяет выдачу записи о поступлении.
    /// </summary>
    [Fact]
    public async Task GetSupplierMovements_ReturnsReceiptTest()
    {
        // Arrange
        var dbApi = fixture.GetDbApi();
        var product = dbApi.WithProduct();
        var supplier = dbApi.WithSupplier();
        dbApi.WithInboundMovement(product, supplier, 5);
        await dbApi.SaveAsync();

        // Act
        var movements = await fixture.Api.SupplierMovements.GetSupplierMovementsAsync();
        var movement = Assert.Single(movements, item => item.ProductId == product.Article && item.SupplierId == supplier.Id);

        // Assert
        Assert.True(movement.Inbound);
        Assert.Equal(5, movement.Quantity);
    }
}
