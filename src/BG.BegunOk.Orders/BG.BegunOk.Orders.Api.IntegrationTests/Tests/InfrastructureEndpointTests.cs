using System.Net;
using System.Text.Json;
using BG.BegunOk.Orders.Api.IntegrationTests.Clients;
using Xunit;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет готовность API и документацию Swagger.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class InfrastructureEndpointTests(ApiFixture fixture)
{
    [Fact]
    public async Task GetHealth_ReturnsHealthyWithCorrelationTest()
    {
        // Arrange
        using var http = fixture.CreateClient();
        var api = new OrdersApiClient(http);
        var correlationId = Guid.NewGuid().ToString("N");

        // Act
        using var response = await api.GetHealthAsync(correlationId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
        Assert.Equal(correlationId, Assert.Single(response.Headers.GetValues("X-Correlation-ID")));
    }

    [Fact]
    public async Task GetOpenApi_DocumentsCheckoutFieldTest()
    {
        // Arrange
        using var http = fixture.CreateClient();
        var api = new OrdersApiClient(http);

        // Act
        var json = await api.GetOpenApiAsync();

        // Assert
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.True(root.GetProperty("paths").GetProperty("/api/orders").TryGetProperty("post", out _));
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("components").GetProperty("schemas")
            .GetProperty("CheckoutRequest").GetProperty("properties").GetProperty("requestId")
            .GetProperty("description").GetString()));
    }
}
