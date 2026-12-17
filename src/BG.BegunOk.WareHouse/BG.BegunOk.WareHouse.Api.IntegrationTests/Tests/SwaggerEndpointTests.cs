using System.Text.Json;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Tests;

/// <summary>Проверяет документацию HTTP API.</summary>
[Collection(WarehouseApiCollection.Name)]
public sealed class SwaggerEndpointTests(WarehouseApiFixture fixture)
{
    /// <summary>Проверяет маршруты, описания DTO и доступность Swagger UI.</summary>
    [Fact]
    public async Task GetSwagger_DocumentsWarehouseRoutesAndDtoFields()
    {
        using var document = JsonDocument.Parse(await fixture.Api.GetOpenApiAsync());
        var root = document.RootElement;
        Assert.True(root.GetProperty("paths").GetProperty("/api/warehouse/products").TryGetProperty("get", out _));
        foreach (var schema in root.GetProperty("components").GetProperty("schemas").EnumerateObject())
        {
            if (!schema.Value.TryGetProperty("properties", out var properties))
                continue;

            foreach (var property in properties.EnumerateObject())
                Assert.False(string.IsNullOrWhiteSpace(property.Value.GetProperty("description").GetString()),
                    $"{schema.Name}.{property.Name}");
        }

        Assert.Contains("Swagger UI", await fixture.Api.GetSwaggerUiAsync());
    }
}
