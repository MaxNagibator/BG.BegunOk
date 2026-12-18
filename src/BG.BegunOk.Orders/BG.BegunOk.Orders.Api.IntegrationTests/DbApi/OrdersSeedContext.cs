using BG.BegunOk.Orders.Api.IntegrationTests.DbApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace BG.BegunOk.Orders.Api.IntegrationTests.DbApi;

/// <summary>
/// Сопоставляет тестовые заказы с таблицей, созданной Liquibase.
/// </summary>
public sealed class OrdersSeedContext(DbContextOptions<OrdersSeedContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        var catalog = model.Entity<CatalogProductTestEntity>();
        catalog.ToTable("catalog_products", "public");
        catalog.HasKey(product => product.Id);
        catalog.Property(product => product.Id).HasColumnName("id").ValueGeneratedNever();
        catalog.Property(product => product.Article).HasColumnName("article");
        catalog.Property(product => product.Name).HasColumnName("name");
        catalog.Property(product => product.Category).HasColumnName("category");
        catalog.Property(product => product.Size).HasColumnName("size");
        catalog.Property(product => product.Price).HasColumnName("price");
        catalog.Property(product => product.Icon).HasColumnName("icon");
        catalog.Property(product => product.Color).HasColumnName("color");
        catalog.Property(product => product.Revision).HasColumnName("revision");

        var order = model.Entity<OrderTestEntity>();
        order.ToTable("orders", "public");
        order.HasKey(nameof(OrderTestEntity.CustomerId), nameof(OrderTestEntity.Id));
        order.Property(nameof(OrderTestEntity.Id)).HasColumnName("id").ValueGeneratedNever();
        order.Property(nameof(OrderTestEntity.CustomerId)).HasColumnName("customer_id");
        order.Property(nameof(OrderTestEntity.Payload)).HasColumnName("payload").HasColumnType("jsonb");
        order.Property(nameof(OrderTestEntity.CreatedAt)).HasColumnName("created_at");
    }
}
