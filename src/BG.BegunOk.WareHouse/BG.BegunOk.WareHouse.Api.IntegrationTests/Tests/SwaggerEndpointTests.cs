using System.Text.Json;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>
/// Проверяет документацию HTTP API.
/// </summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class SwaggerEndpointTests(WarehouseApiFixture fixture)
{
    /// <summary>
    /// Проверяет маршруты, описания DTO и доступность Swagger UI.
    /// </summary>
    [Fact]
    public async Task GetSwagger_DocumentsWarehouseRoutesAndDtoFieldsTest()
    {
        // Arrange
        const string productsRoute = "/api/warehouse/products";

        // Act
        var openApi = await fixture.Api.GetOpenApiAsync();
        var swaggerUi = await fixture.Api.GetSwaggerUiAsync();

        // Assert
        using var document = JsonDocument.Parse(openApi);
        var root = document.RootElement;
        Assert.True(root.GetProperty("paths").GetProperty(productsRoute).TryGetProperty("get", out _));
        foreach (var schema in root.GetProperty("components").GetProperty("schemas").EnumerateObject())
        {
            if (!schema.Value.TryGetProperty("properties", out var properties))
                continue;

            foreach (var property in properties.EnumerateObject())
                Assert.False(string.IsNullOrWhiteSpace(property.Value.GetProperty("description").GetString()),
                    $"{schema.Name}.{property.Name}");
        }

        Assert.Contains("Swagger UI", swaggerUi);
    }
}
