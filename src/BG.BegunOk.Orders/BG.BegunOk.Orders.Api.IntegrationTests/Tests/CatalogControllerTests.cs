using BG.BegunOk.Orders.Api.IntegrationTests.Clients.Dto;
using System.Net;
using System.Net.Http.Json;
using BG.BegunOk.Orders.Api.IntegrationTests.Clients;
using Xunit;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Tests;

/// <summary>
/// Позитивные HTTP-сценарии контроллера Catalog.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class CatalogControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Выдаёт каталог продуктов.
    /// </summary>
    [Fact]
    public async Task Get_ReturnsCatalogTest()
    {
        // Arrange
        using var http = fixture.CreateClient();
        var api = new OrdersApiClient(http).Catalog;

        // Act
        using var response = await api.GetAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty((await response.Content.ReadFromJsonAsync<ProductResponse[]>())!);
    }

}
