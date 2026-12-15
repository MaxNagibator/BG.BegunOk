using BG.BegunOk.WareHouse.Repo.Repositories;
using Npgsql;

namespace BG.BegunOk.WareHouse.Repo;

public sealed class UnitOfWork : IDisposable
{
    private readonly NpgsqlConnection connection;
    private readonly NpgsqlTransaction transaction;

    public UnitOfWork(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        this.connection = connection;
        this.transaction = transaction;
        Products = new PostgresProductRepository(connection, transaction);
        Suppliers = new PostgresSupplierRepository(connection, transaction);
        Allocations = new PostgresAllocationRepository(connection, transaction);
        SupplierMovements = new PostgresSupplierMovementRepository(connection, transaction);
    }

    public IProductRepository Products { get; }
    public ISupplierRepository Suppliers { get; }
    public IAllocationRepository Allocations { get; }
    public ISupplierMovementRepository SupplierMovements { get; }

    public void Commit()
    {
        transaction.Commit();
    }

    public void Dispose()
    {
        try
        {
            transaction.Dispose();
        }
        finally
        {
            connection.Dispose();
        }
    }
}
