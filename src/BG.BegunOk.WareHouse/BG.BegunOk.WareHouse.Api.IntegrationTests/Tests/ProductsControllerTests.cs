using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;
using System.Net;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет операции с товарами и логирование ошибки.
/// </summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class ProductsControllerTests(WarehouseApiFixture fixture)
{
    /// <summary>
    /// Проверяет выдачу карточки товара из базы.
    /// </summary>
    [Fact]
    public async Task GetProducts_ReturnsCreatedProductTest()
    {
        // Arrange
        var dbApi = fixture.GetDbApi();
        var product = dbApi.WithProduct();
        await dbApi.SaveAsync();

        // Act
        var result = await fixture.Api.Products.GetProductsAsync();

        // Assert
        Assert.Contains(new ProductResponse(product.Id, product.Article, product.Name), result);
    }

    /// <summary>
    /// Проверяет создание карточки с новым идентификатором.
    /// </summary>
    [Fact]
    public async Task PostProduct_CreatesProductTest()
    {
        // Arrange
        var request = new CreateProductRequest(Guid.NewGuid().ToString("N"), "Товар для создания");

        // Act
        using var response = await fixture.Api.Products.CreateProductAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var created = Assert.Single(await fixture.Api.Products.GetProductsAsync(), item => item.Article == request.Article);
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal(request.Name, created.Name);
    }

    /// <summary>
    /// Проверяет изменение названия по идентификатору.
    /// </summary>
    [Fact]
    public async Task PutProduct_UpdatesNameTest()
    {
        // Arrange
        var dbApi = fixture.GetDbApi();
        var product = dbApi.WithProduct();
        await dbApi.SaveAsync();

        // Act
        using var response = await fixture.Api.Products.UpdateProductAsync(new UpdateProductRequest(product.Id, "Новое название"));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(new ProductResponse(product.Id, product.Article, "Новое название"), await fixture.Api.Products.GetProductsAsync());
    }

    /// <summary>
    /// Проверяет исключение удалённой карточки из выдачи.
    /// </summary>
    [Fact]
    public async Task DeleteProduct_HidesCardTest()
    {
        // Arrange
        var dbApi = fixture.GetDbApi();
        var product = dbApi.WithProduct();
        await dbApi.SaveAsync();

        // Act
        using var response = await fixture.Api.Products.DeleteProductAsync(product.Id);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain(await fixture.Api.Products.GetProductsAsync(), item => item.Id == product.Id);
    }

    /// <summary>
    /// Сверяет идентификаторы ошибки и запроса с логами.
    /// </summary>
    [Fact]
    public async Task InvalidProduct_LogsBothEventsAndReturnsMatchingErrorIdTest()
    {
        // Arrange
        var correlationId = Guid.NewGuid().ToString("N");

        // Act
        using var response = await fixture.Api.Products.CreateProductAsync(new CreateProductRequest(null, null), correlationId);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(correlationId, Assert.Single(response.Headers.GetValues(RequestLoggingMiddleware.CorrelationHeader)));
        var errorId = Assert.Single(response.Headers.GetValues(RequestLoggingMiddleware.ErrorHeader));

        var entries = fixture.Logs.Entries.Where(item => Equals(item.Value["CorrelationId"], correlationId)).ToArray();
        Assert.Collection(entries,
            started =>
            {
                Assert.Equal("RequestStarted", started.Key.Name);
                Assert.Equal("warehouse-test-user", started.Value["UserId"]);
                Assert.IsType<DateTimeOffset>(started.Value["TimestampUtc"]);
            },
            completed =>
            {
                Assert.Equal("RequestCompleted", completed.Key.Name);
                Assert.Equal(400, completed.Value["StatusCode"]);
                Assert.Equal(errorId, completed.Value["ErrorId"]);
                Assert.IsType<double>(completed.Value["ElapsedMs"]);
            });
    }
}
