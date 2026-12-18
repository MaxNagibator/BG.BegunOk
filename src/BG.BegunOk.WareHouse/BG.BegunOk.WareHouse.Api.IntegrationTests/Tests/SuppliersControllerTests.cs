using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;
using System.Net;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет операции с карточками поставщиков.
/// </summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class SuppliersControllerTests(WarehouseApiFixture fixture)
{
    /// <summary>
    /// Проверяет выдачу карточки поставщика из базы.
    /// </summary>
    [Fact]
    public async Task GetSuppliers_ReturnsCreatedSupplierTest()
    {
        // Arrange
        var dbApi = fixture.GetDbApi();
        var supplier = dbApi.WithSupplier();
        await dbApi.SaveAsync();

        // Act
        var result = await fixture.Api.Suppliers.GetSuppliersAsync();

        // Assert
        Assert.Contains(new SupplierResponse(supplier.Id, supplier.Name, supplier.Contact), result);
    }

    /// <summary>
    /// Проверяет сохранение названия и контакта.
    /// </summary>
    [Fact]
    public async Task PostSupplier_CreatesCardTest()
    {
        // Arrange
        var request = new SupplierRequest(Guid.NewGuid().ToString("N"), "contact");

        // Act
        using var response = await fixture.Api.Suppliers.CreateSupplierAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var created = Assert.Single(await fixture.Api.Suppliers.GetSuppliersAsync(), item => item.Name == request.Name);
        Assert.Equal(request.Contact, created.Contact);
    }

    /// <summary>
    /// Проверяет изменение контакта поставщика.
    /// </summary>
    [Fact]
    public async Task PutSupplier_UpdatesContactTest()
    {
        // Arrange
        var dbApi = fixture.GetDbApi();
        var supplier = dbApi.WithSupplier();
        await dbApi.SaveAsync();

        // Act
        using var response = await fixture.Api.Suppliers.UpdateSupplierAsync(supplier.Id,
            new SupplierRequest(supplier.Name, "updated"));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(new SupplierResponse(supplier.Id, supplier.Name, "updated"), await fixture.Api.Suppliers.GetSuppliersAsync());
    }

    /// <summary>
    /// Проверяет удаление поставщика без движений.
    /// </summary>
    [Fact]
    public async Task DeleteSupplier_RemovesUnusedCardTest()
    {
        // Arrange
        var dbApi = fixture.GetDbApi();
        var supplier = dbApi.WithSupplier();
        await dbApi.SaveAsync();

        // Act
        using var response = await fixture.Api.Suppliers.DeleteSupplierAsync(supplier.Id);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain(await fixture.Api.Suppliers.GetSuppliersAsync(), item => item.Id == supplier.Id);
    }
}
