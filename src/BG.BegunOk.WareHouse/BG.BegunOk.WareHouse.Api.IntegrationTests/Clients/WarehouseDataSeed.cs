using BG.BegunOk.WareHouse.Api.Dto.Products;
using BG.BegunOk.WareHouse.Api.Dto.Suppliers;
using BG.BegunOk.WareHouse.Repo.Models;
using Microsoft.EntityFrameworkCore;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients;

/// <summary>Собирает связанные данные одного тестового сценария.</summary>
public sealed class WarehouseDataSeed(DbContextOptions<WarehouseSeedContext> options)
{
    private readonly Dictionary<Guid, Product> products = new();
    private readonly List<object> relatedRows = new();

    /// <summary>Добавляет товар с уникальным артикулом и заданным остатком.</summary>
    public WarehouseDataSeed WithProduct(out ProductResponse product, int available = 0)
    {
        product = new ProductResponse(Guid.NewGuid(), Guid.NewGuid().ToString("N"), "Тестовый товар");
        products.Add(product.Id, new Product(product.Id, product.Article, product.Name, available, false));
        return this;
    }

    /// <summary>Добавляет поставщика с уникальным названием.</summary>
    public WarehouseDataSeed WithSupplier(out SupplierResponse supplier)
    {
        supplier = new SupplierResponse(Guid.NewGuid(), Guid.NewGuid().ToString("N"), null);
        relatedRows.Add(new Supplier(supplier.Id, supplier.Name, supplier.Contact));
        return this;
    }

    /// <summary>Записывает поступление и увеличивает доступный остаток.</summary>
    public WarehouseDataSeed WithInboundMovement(ProductResponse product, SupplierResponse supplier, int quantity)
    {
        ChangeAvailable(product.Id, quantity);
        relatedRows.Add(new SeedSupplierMovement(0, supplier.Id, product.Id, quantity, true, DateTime.UtcNow));
        return this;
    }

    /// <summary>Создаёт активный резерв и уменьшает доступный остаток.</summary>
    public WarehouseDataSeed WithReservation(ProductResponse product, int quantity, out Guid requestId)
    {
        ChangeAvailable(product.Id, -quantity);
        var customerId = Guid.NewGuid();
        requestId = Guid.NewGuid();
        relatedRows.Add(new SeedAllocation(customerId, requestId, DateTime.UtcNow.AddMinutes(15)));
        relatedRows.Add(new SeedAllocationItem(customerId, requestId, product.Id, quantity));
        return this;
    }

    /// <summary>Сохраняет весь набор в одной транзакции EF Core.</summary>
    public async Task SaveAsync()
    {
        await using var context = new WarehouseSeedContext(options);
        context.AddRange(products.Values);
        context.AddRange(relatedRows);
        await context.SaveChangesAsync();
    }

    private void ChangeAvailable(Guid productId, int delta)
    {
        var product = products[productId];
        products[productId] = product with { Available = checked(product.Available + delta) };
    }
}
