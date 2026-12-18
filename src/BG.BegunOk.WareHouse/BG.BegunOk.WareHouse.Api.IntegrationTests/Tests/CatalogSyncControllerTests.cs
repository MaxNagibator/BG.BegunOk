using System.Net;
using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет повторную и запоздавшую доставку карточки из каталога.
/// </summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class CatalogSyncControllerTests(WarehouseApiFixture fixture)
{
    /// <summary>
    /// Создаёт карточку, обновляет её и игнорирует предыдущую версию.
    /// </summary>
    [Fact]
    public async Task Sync_UpsertsOnlyNewerVersionTest()
    {
        // Arrange
        var request = new SyncProductRequest(Guid.NewGuid().ToString("N"), "Первое название", 1);

        // Act
        using var created = await fixture.Api.CatalogSync.SyncAsync(request, WarehouseApiFactory.CatalogKey);
        var original = Assert.Single(await fixture.Api.Products.GetProductsAsync(), item => item.Article == request.Article);
        using var updated = await fixture.Api.CatalogSync.SyncAsync(
            request with { Name = "Обновлённое название", Revision = 2 }, WarehouseApiFactory.CatalogKey);
        using var late = await fixture.Api.CatalogSync.SyncAsync(request, WarehouseApiFactory.CatalogKey);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, created.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, late.StatusCode);
        var current = Assert.Single(await fixture.Api.Products.GetProductsAsync(), item => item.Article == request.Article);
        Assert.Equal(original.Id, current.Id);
        Assert.Equal("Обновлённое название", current.Name);
    }

    /// <summary>
    /// Отклоняет запрос с неверным ключом сервиса.
    /// </summary>
    [Fact]
    public async Task Sync_RejectsInvalidKeyTest()
    {
        // Arrange
        var request = new SyncProductRequest(Guid.NewGuid().ToString("N"), "Тестовый товар", 1);

        // Act
        using var response = await fixture.Api.CatalogSync.SyncAsync(request, "invalid");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
