using BG.BegunOk.WareHouse.Repo.Models;
using Dapper;
using Npgsql;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public sealed class PostgresSupplierMovementReader(NpgsqlDataSource dataSource)
{
    public IReadOnlyList<SupplierMovement> GetSupplierMovements()
    {
        using var connection = dataSource.OpenConnection();
        return ReadSupplierMovements(connection);
    }

    public static IReadOnlyList<SupplierMovement> ReadSupplierMovements(NpgsqlConnection connection,
        NpgsqlTransaction? transaction = null)
    {
        return connection.Query<SupplierMovement>("""
            SELECT m.supplier_id AS SupplierId, p.article AS ProductId, m.quantity, m.inbound, m.occurred_at AS At
            FROM public.supplier_movements m JOIN public.products p ON p.id = m.product_id
            ORDER BY m.id DESC
            """, transaction: transaction).AsList();
    }
}
