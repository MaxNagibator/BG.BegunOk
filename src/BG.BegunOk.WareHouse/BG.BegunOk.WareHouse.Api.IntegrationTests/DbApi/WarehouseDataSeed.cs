using BG.BegunOk.WareHouse.Api.IntegrationTests.DbApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.DbApi;

/// <summary>
/// Собирает связанные данные одного тестового сценария.
/// </summary>
public sealed class WarehouseDataSeed(DbContextOptions<WarehouseSeedContext> options)
{
    private readonly List<BaseTestEntity> entities = new();

    /// <summary>
    /// Добавляет товар с уникальным артикулом и заданным остатком.
    /// </summary>
    public ProductTestEntity WithProduct(int available = 0)
    {
        var product = new ProductTestEntity(Guid.NewGuid(), Guid.NewGuid().ToString("N"), "Тестовый товар", available, false);
        entities.Add(product);
        return product;
    }

    /// <summary>
    /// Добавляет поставщика с уникальным названием.
    /// </summary>
    public SupplierTestEntity WithSupplier()
    {
        var supplier = new SupplierTestEntity(Guid.NewGuid(), Guid.NewGuid().ToString("N"), null);
        entities.Add(supplier);
        return supplier;
    }

    /// <summary>
    /// Записывает поступление и увеличивает доступный остаток.
    /// </summary>
    public SupplierMovementTestEntity WithInboundMovement(ProductTestEntity product, SupplierTestEntity supplier, int quantity)
    {
        ChangeAvailable(product.Id, quantity);
        var movement = new SupplierMovementTestEntity(0, supplier.Id, product.Id, quantity, true, DateTime.UtcNow);
        entities.Add(movement);
        return movement;
    }

    /// <summary>
    /// Создаёт активный резерв и уменьшает доступный остаток.
    /// </summary>
    public AllocationTestEntity WithReservation(ProductTestEntity product, int quantity)
    {
        ChangeAvailable(product.Id, -quantity);
        var customerId = Guid.NewGuid();
        var requestId = Guid.NewGuid();
        var allocation = new AllocationTestEntity(customerId, requestId, DateTime.UtcNow.AddMinutes(15));
        entities.Add(allocation);
        entities.Add(new AllocationItemTestEntity(customerId, requestId, product.Id, quantity));
        return allocation;
    }

    /// <summary>
    /// Сохраняет весь набор в одной транзакции EF Core.
    /// </summary>
    public async Task SaveAsync()
    {
        await using var context = new WarehouseSeedContext(options);
        context.AddRange(entities);
        await context.SaveChangesAsync();
    }

    private void ChangeAvailable(Guid productId, int delta)
    {
        var product = entities.OfType<ProductTestEntity>().Single(item => item.Id == productId);
        product.Available = checked(product.Available + delta);
    }
}
