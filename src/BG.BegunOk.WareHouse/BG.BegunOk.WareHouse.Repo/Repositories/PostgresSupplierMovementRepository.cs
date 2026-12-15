using BG.BegunOk.WareHouse.Repo.Models;
using Dapper;
using Npgsql;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public sealed class PostgresSupplierMovementRepository(NpgsqlConnection connection, NpgsqlTransaction transaction)
    : ISupplierMovementRepository
{
    public IReadOnlyList<SupplierMovement> ListSupplierMovements()
    {
        return PostgresSupplierMovementReader.ReadSupplierMovements(connection, transaction);
    }

    public void CreateSupplierMovement(SupplierMovement movement)
    {
        connection.Execute("""
            INSERT INTO public.supplier_movements (supplier_id, product_id, quantity, inbound, occurred_at)
            VALUES (@SupplierId, (SELECT id FROM public.products WHERE article = @ProductId), @Quantity, @Inbound, @At)
            """, movement, transaction);
    }
}
