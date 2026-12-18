using System.Net;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет готовность API и базы данных.
/// </summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class HealthEndpointTests(WarehouseApiFixture fixture)
{
    /// <summary>
    /// Проверяет готовность API и идентификатор ответа.
    /// </summary>
    [Fact]
    public async Task GetHealth_ReturnsHealthyTest()
    {
        // Arrange
        var correlationId = Guid.NewGuid().ToString("N");

        // Act
        using var response = await fixture.Api.GetHealthAsync(correlationId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(correlationId, Assert.Single(response.Headers.GetValues(RequestLoggingMiddleware.CorrelationHeader)));
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
