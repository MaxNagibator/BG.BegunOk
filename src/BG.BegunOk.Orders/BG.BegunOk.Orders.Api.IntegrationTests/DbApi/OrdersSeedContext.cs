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
        var order = model.Entity<OrderTestEntity>();
        order.ToTable("orders", "public");
        order.HasKey(nameof(OrderTestEntity.CustomerId), nameof(OrderTestEntity.Id));
        order.Property(nameof(OrderTestEntity.Id)).HasColumnName("id").ValueGeneratedNever();
        order.Property(nameof(OrderTestEntity.CustomerId)).HasColumnName("customer_id");
        order.Property(nameof(OrderTestEntity.Payload)).HasColumnName("payload").HasColumnType("jsonb");
        order.Property(nameof(OrderTestEntity.CreatedAt)).HasColumnName("created_at");
    }
}
