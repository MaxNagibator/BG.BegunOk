using Dapper;
using Npgsql;

namespace BG.BegunOk.WareHouse.Repo;

public sealed class UnitOfWorkFactory(NpgsqlDataSource dataSource, Dictionary<string, int> initialStock)
{
    public UnitOfWork BeginTransaction()
    {
        var connection = dataSource.OpenConnection();
        try
        {
            var transaction = connection.BeginTransaction();
            // Serialize stock operations so reservations and supplier movements share a consistent balance.
            var initialized = connection.QuerySingle<bool>(
                "SELECT initialized FROM public.inventory WHERE id = 1 FOR UPDATE", transaction: transaction);
            if (!initialized)
            {
                foreach (var (id, quantity) in initialStock)
                {
                    connection.Execute("""
                        INSERT INTO public.products (id, article, available)
                        VALUES (md5('begunok.warehouse:' || @id)::uuid, @id, @quantity)
                        ON CONFLICT (article) DO NOTHING
                        """, new { id, quantity }, transaction);
                }
                connection.Execute("UPDATE public.inventory SET initialized = true WHERE id = 1", transaction: transaction);
            }
            return new UnitOfWork(connection, transaction);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
