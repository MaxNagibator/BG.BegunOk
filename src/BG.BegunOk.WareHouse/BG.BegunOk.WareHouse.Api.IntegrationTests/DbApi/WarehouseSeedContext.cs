using BG.BegunOk.WareHouse.Api.IntegrationTests.DbApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.DbApi;

/// <summary>
/// Отображает тестовые фикстуры на схему PostgreSQL, созданную миграциями склада.
/// </summary>
public sealed class WarehouseSeedContext(DbContextOptions<WarehouseSeedContext> options) : DbContext(options)
{
    /// <summary>
    /// Настраивает таблицы, ключи и зависимости для вставки тестовых данных.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder model)
    {
        var product = model.Entity<ProductTestEntity>();
        product.ToTable("products", "public");
        product.HasKey(nameof(ProductTestEntity.Id));
        product.Property(nameof(ProductTestEntity.Id)).HasColumnName("id").ValueGeneratedNever();
        product.Property(nameof(ProductTestEntity.Article)).HasColumnName("article");
        product.Property(nameof(ProductTestEntity.Name)).HasColumnName("name");
        product.Property(nameof(ProductTestEntity.Available)).HasColumnName("available");
        product.Property(nameof(ProductTestEntity.IsDeleted)).HasColumnName("is_deleted");

        var supplier = model.Entity<SupplierTestEntity>();
        supplier.ToTable("suppliers", "public");
        supplier.HasKey(nameof(SupplierTestEntity.Id));
        supplier.Property(nameof(SupplierTestEntity.Id)).HasColumnName("id").ValueGeneratedNever();
        supplier.Property(nameof(SupplierTestEntity.Name)).HasColumnName("name");
        supplier.Property(nameof(SupplierTestEntity.Contact)).HasColumnName("contact");

        var allocation = model.Entity<AllocationTestEntity>();
        allocation.ToTable("allocations", "public");
        allocation.HasKey(nameof(AllocationTestEntity.CustomerId), nameof(AllocationTestEntity.RequestId));
        allocation.Property(nameof(AllocationTestEntity.CustomerId)).HasColumnName("customer_id");
        allocation.Property(nameof(AllocationTestEntity.RequestId)).HasColumnName("request_id");
        allocation.Property(nameof(AllocationTestEntity.ExpiresAt)).HasColumnName("expires_at");

        var item = model.Entity<AllocationItemTestEntity>();
        item.ToTable("allocation_items", "public");
        item.HasKey(nameof(AllocationItemTestEntity.CustomerId), nameof(AllocationItemTestEntity.RequestId), nameof(AllocationItemTestEntity.ProductId));
        item.Property(nameof(AllocationItemTestEntity.CustomerId)).HasColumnName("customer_id");
        item.Property(nameof(AllocationItemTestEntity.RequestId)).HasColumnName("request_id");
        item.Property(nameof(AllocationItemTestEntity.ProductId)).HasColumnName("product_id");
        item.Property(nameof(AllocationItemTestEntity.Quantity)).HasColumnName("quantity");
        item.HasOne<AllocationTestEntity>().WithMany().HasForeignKey(nameof(AllocationItemTestEntity.CustomerId), nameof(AllocationItemTestEntity.RequestId));
        item.HasOne<ProductTestEntity>().WithMany().HasForeignKey(nameof(AllocationItemTestEntity.ProductId));

        var movement = model.Entity<SupplierMovementTestEntity>();
        movement.ToTable("supplier_movements", "public");
        movement.HasKey(nameof(SupplierMovementTestEntity.Id));
        movement.Property(nameof(SupplierMovementTestEntity.Id)).HasColumnName("id").UseIdentityAlwaysColumn();
        movement.Property(nameof(SupplierMovementTestEntity.SupplierId)).HasColumnName("supplier_id");
        movement.Property(nameof(SupplierMovementTestEntity.ProductId)).HasColumnName("product_id");
        movement.Property(nameof(SupplierMovementTestEntity.Quantity)).HasColumnName("quantity");
        movement.Property(nameof(SupplierMovementTestEntity.Inbound)).HasColumnName("inbound");
        movement.Property(nameof(SupplierMovementTestEntity.OccurredAt)).HasColumnName("occurred_at");
        movement.HasOne<SupplierTestEntity>().WithMany().HasForeignKey(nameof(SupplierMovementTestEntity.SupplierId));
        movement.HasOne<ProductTestEntity>().WithMany().HasForeignKey(nameof(SupplierMovementTestEntity.ProductId));
    }
}
