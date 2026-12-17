using System.Net;
using BG.BegunOk.WareHouse.Api.Dto.Suppliers;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>Проверяет операции с карточками поставщиков.</summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class SuppliersControllerTests(WarehouseApiFixture fixture)
{
    /// <summary>Проверяет выдачу карточки поставщика из базы.</summary>
    [Fact]
    public async Task GetSuppliers_ReturnsCreatedSupplier()
    {
        await fixture.Database.WithSupplier(out var supplier).SaveAsync();
        Assert.Contains(supplier, await fixture.Api.Suppliers.GetSuppliersAsync());
    }

    /// <summary>Проверяет сохранение названия и контакта.</summary>
    [Fact]
    public async Task PostSupplier_CreatesCard()
    {
        var request = new SupplierCardRequest(Guid.NewGuid().ToString("N"), "contact");
        using var response = await fixture.Api.Suppliers.CreateSupplierAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var created = Assert.Single(await fixture.Api.Suppliers.GetSuppliersAsync(), item => item.Name == request.Name);
        Assert.Equal(request.Contact, created.Contact);
    }

    /// <summary>Проверяет изменение контакта поставщика.</summary>
    [Fact]
    public async Task PutSupplier_UpdatesContact()
    {
        await fixture.Database.WithSupplier(out var supplier).SaveAsync();
        using var response = await fixture.Api.Suppliers.UpdateSupplierAsync(supplier.Id,
            new SupplierCardRequest(supplier.Name, "updated"));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(supplier with { Contact = "updated" }, await fixture.Api.Suppliers.GetSuppliersAsync());
    }

    /// <summary>Проверяет удаление поставщика без движений.</summary>
    [Fact]
    public async Task DeleteSupplier_RemovesUnusedCard()
    {
        await fixture.Database.WithSupplier(out var supplier).SaveAsync();
        using var response = await fixture.Api.Suppliers.DeleteSupplierAsync(supplier.Id);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain(await fixture.Api.Suppliers.GetSuppliersAsync(), item => item.Id == supplier.Id);
    }
}
