using System.Net;
using BG.BegunOk.WareHouse.Api.Dto.SupplierMovements;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>Проверяет регистрацию и выдачу движений.</summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class SupplierMovementsControllerTests(WarehouseApiFixture fixture)
{
    /// <summary>Проверяет увеличение остатка после поступления.</summary>
    [Fact]
    public async Task PostSupplierMovement_ReceivesStock()
    {
        await fixture.Database.WithProduct(out var product).WithSupplier(out var supplier).SaveAsync();
        using var response = await fixture.Api.SupplierMovements.CreateSupplierMovementAsync(
            new SupplierOperationRequest(supplier.Id, product.Article, 5, "inbound"));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(5, Assert.Single(await fixture.Api.Inventory.GetStockAsync(), item => item.ProductId == product.Article).Available);
    }

    /// <summary>Проверяет выдачу записи о поступлении.</summary>
    [Fact]
    public async Task GetSupplierMovements_ReturnsReceipt()
    {
        await fixture.Database.WithProduct(out var product)
            .WithSupplier(out var supplier)
            .WithInboundMovement(product, supplier, 5)
            .SaveAsync();
        var movements = await fixture.Api.SupplierMovements.GetSupplierMovementsAsync();
        var movement = Assert.Single(movements, item => item.ProductId == product.Article && item.SupplierId == supplier.Id);
        Assert.True(movement.Inbound);
        Assert.Equal(5, movement.Quantity);
    }
}
