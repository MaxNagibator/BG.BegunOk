using System.Net;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>Проверяет готовность API и базы данных.</summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class HealthEndpointTests(WarehouseApiFixture fixture)
{
    /// <summary>Проверяет готовность API и идентификатор ответа.</summary>
    [Fact]
    public async Task GetHealth_ReturnsHealthy()
    {
        using var response = await fixture.Api.GetHealthAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(Assert.Single(response.Headers.GetValues(RequestLoggingMiddleware.CorrelationHeader))));
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
