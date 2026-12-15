using BG.BegunOk.WareHouse.Repo.Models;
using Dapper;
using Npgsql;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public sealed class PostgresSupplierReader(NpgsqlDataSource dataSource)
{
    public IReadOnlyList<Supplier> GetSuppliers()
    {
        using var connection = dataSource.OpenConnection();
        return ReadSuppliers(connection);
    }

    public static IReadOnlyList<Supplier> ReadSuppliers(NpgsqlConnection connection, NpgsqlTransaction? transaction = null)
    {
        return connection.Query<Supplier>("SELECT id, name, contact FROM public.suppliers ORDER BY name, id",
            transaction: transaction).AsList();
    }
}
