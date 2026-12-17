using BG.BegunOk.WareHouse.Repo.Models;
using Microsoft.EntityFrameworkCore;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients;

/// <summary>Отображает тестовые фикстуры на схему PostgreSQL, созданную миграциями склада.</summary>
public sealed class WarehouseSeedContext(DbContextOptions<WarehouseSeedContext> options) : DbContext(options)
{
    /// <summary>Настраивает таблицы, ключи и зависимости для вставки тестовых данных.</summary>
    protected override void OnModelCreating(ModelBuilder model)
    {
        var product = model.Entity<Product>();
        product.ToTable("products", "public");
        product.HasKey(nameof(Product.Id));
        product.Property(nameof(Product.Id)).HasColumnName("id").ValueGeneratedNever();
        product.Property(nameof(Product.Article)).HasColumnName("article");
        product.Property(nameof(Product.Name)).HasColumnName("name");
        product.Property(nameof(Product.Available)).HasColumnName("available");
        product.Property(nameof(Product.IsDeleted)).HasColumnName("is_deleted");

        var supplier = model.Entity<Supplier>();
        supplier.ToTable("suppliers", "public");
        supplier.HasKey(nameof(Supplier.Id));
        supplier.Property(nameof(Supplier.Id)).HasColumnName("id").ValueGeneratedNever();
        supplier.Property(nameof(Supplier.Name)).HasColumnName("name");
        supplier.Property(nameof(Supplier.Contact)).HasColumnName("contact");

        var allocation = model.Entity<SeedAllocation>();
        allocation.ToTable("allocations", "public");
        allocation.HasKey(nameof(SeedAllocation.CustomerId), nameof(SeedAllocation.RequestId));
        allocation.Property(nameof(SeedAllocation.CustomerId)).HasColumnName("customer_id");
        allocation.Property(nameof(SeedAllocation.RequestId)).HasColumnName("request_id");
        allocation.Property(nameof(SeedAllocation.ExpiresAt)).HasColumnName("expires_at");

        var item = model.Entity<SeedAllocationItem>();
        item.ToTable("allocation_items", "public");
        item.HasKey(nameof(SeedAllocationItem.CustomerId), nameof(SeedAllocationItem.RequestId), nameof(SeedAllocationItem.ProductId));
        item.Property(nameof(SeedAllocationItem.CustomerId)).HasColumnName("customer_id");
        item.Property(nameof(SeedAllocationItem.RequestId)).HasColumnName("request_id");
        item.Property(nameof(SeedAllocationItem.ProductId)).HasColumnName("product_id");
        item.Property(nameof(SeedAllocationItem.Quantity)).HasColumnName("quantity");
        item.HasOne<SeedAllocation>().WithMany().HasForeignKey(nameof(SeedAllocationItem.CustomerId), nameof(SeedAllocationItem.RequestId));
        item.HasOne<Product>().WithMany().HasForeignKey(nameof(SeedAllocationItem.ProductId));

        var movement = model.Entity<SeedSupplierMovement>();
        movement.ToTable("supplier_movements", "public");
        movement.HasKey(nameof(SeedSupplierMovement.Id));
        movement.Property(nameof(SeedSupplierMovement.Id)).HasColumnName("id").UseIdentityAlwaysColumn();
        movement.Property(nameof(SeedSupplierMovement.SupplierId)).HasColumnName("supplier_id");
        movement.Property(nameof(SeedSupplierMovement.ProductId)).HasColumnName("product_id");
        movement.Property(nameof(SeedSupplierMovement.Quantity)).HasColumnName("quantity");
        movement.Property(nameof(SeedSupplierMovement.Inbound)).HasColumnName("inbound");
        movement.Property(nameof(SeedSupplierMovement.OccurredAt)).HasColumnName("occurred_at");
        movement.HasOne<Supplier>().WithMany().HasForeignKey(nameof(SeedSupplierMovement.SupplierId));
        movement.HasOne<Product>().WithMany().HasForeignKey(nameof(SeedSupplierMovement.ProductId));
    }
}
