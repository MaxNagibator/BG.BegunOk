using System.Text.Json;
using BG.BegunOk.Orders.Api.IntegrationTests.DbApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace BG.BegunOk.Orders.Api.IntegrationTests.DbApi;

/// <summary>
/// Собирает и сохраняет тестовые данные одного сценария.
/// </summary>
public sealed class OrdersDbApi(DbContextOptions<OrdersSeedContext> options)
{
    private readonly List<BaseTestEntity> entities = new();

    public OrderTestEntity WithOrder(Guid customerId)
    {
        var id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var payload = JsonSerializer.Serialize(new
        {
            Id = id, CustomerId = customerId, Address = "Улица Садовая, 15",
            Items = Array.Empty<object>(), Total = 0, CreatedAt = now, Status = "accepted", PaymentMethod = "mock"
        });
        var order = new OrderTestEntity(id, customerId, payload, now);
        entities.Add(order);
        return order;
    }

    public CatalogProductTestEntity WithCatalogProduct()
    {
        var product = new CatalogProductTestEntity(Guid.NewGuid().ToString(), Guid.NewGuid().ToString("N"));
        entities.Add(product);
        return product;
    }

    public async Task SaveAsync()
    {
        await using var context = new OrdersSeedContext(options);
        context.AddRange(entities);
        await context.SaveChangesAsync();
    }
}
