using BG.BegunOk.WareHouse.Api.Dto.Products;
using BG.BegunOk.WareHouse.Api.Dto.Suppliers;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients;

/// <summary>Создаёт независимые наборы данных для тестовой базы склада.</summary>
public sealed class WarehouseDatabaseClient(NpgsqlDataSource dataSource)
{
    /// <summary>Добавляет товар в новый набор данных.</summary>
    public WarehouseDataSeed WithProduct(out ProductResponse product, int available = 0)
    {
        return CreateSeed().WithProduct(out product, available);
    }

    /// <summary>Добавляет поставщика в новый набор данных.</summary>
    public WarehouseDataSeed WithSupplier(out SupplierResponse supplier)
    {
        return CreateSeed().WithSupplier(out supplier);
    }

    private WarehouseDataSeed CreateSeed()
    {
        var options = new DbContextOptionsBuilder<WarehouseSeedContext>().UseNpgsql(dataSource).Options;
        return new WarehouseDataSeed(options);
    }
}
