using BG.BegunOk.WareHouse.Repo.Models;
using Dapper;
using Npgsql;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public sealed class PostgresSupplierRepository(NpgsqlConnection connection, NpgsqlTransaction transaction)
    : ISupplierRepository
{
    public Supplier? FindSupplier(Guid id)
    {
        return connection.QuerySingleOrDefault<Supplier>("SELECT id, name, contact FROM public.suppliers WHERE id = @id",
            new { id }, transaction);
    }

    public static IReadOnlyList<Supplier> GetSuppliers(NpgsqlDataSource dataSource)
    {
        using var connection = dataSource.OpenConnection();
        return connection.Query<Supplier>("SELECT id, name, contact FROM public.suppliers ORDER BY name, id").AsList();
    }

    public void CreateSupplier(Supplier supplier)
    {
        connection.Execute("INSERT INTO public.suppliers (id, name, contact) VALUES (@Id, @Name, @Contact)",
            supplier, transaction);
    }

    public bool UpdateSupplier(Supplier supplier)
    {
        return connection.Execute("UPDATE public.suppliers SET name = @Name, contact = @Contact WHERE id = @Id",
            supplier, transaction) != 0;
    }

    public bool DeleteSupplier(Guid id)
    {
        return connection.Execute("""
            DELETE FROM public.suppliers WHERE id = @id
                AND NOT EXISTS (SELECT 1 FROM public.supplier_movements WHERE supplier_id = @id)
            """, new { id }, transaction) != 0;
    }
}
