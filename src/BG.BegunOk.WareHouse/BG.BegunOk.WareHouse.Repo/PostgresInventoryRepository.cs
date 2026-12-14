using System.Text.Json;
using BG.BegunOk.WareHouse.Bll;
using Npgsql;
using NpgsqlTypes;

namespace BG.BegunOk.WareHouse.Repo;

public sealed class PostgresInventoryRepository(NpgsqlDataSource dataSource, Dictionary<string, int> initialStock)
    : IInventoryRepository
{
    public TResult WithInventory<TResult>(Func<Dictionary<string, int>,
        Dictionary<(Guid Customer, Guid Request), Allocation>, WarehouseRecords, TResult> operation)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();

        using var read = new NpgsqlCommand(
            "SELECT state FROM public.inventory WHERE id = 1 FOR UPDATE", connection, transaction);
        var stored = (string)read.ExecuteScalar()!;
        var state = JsonSerializer.Deserialize<InventoryState>(stored) ?? throw new InvalidOperationException("Missing warehouse state.");
        var available = state.Available ?? new Dictionary<string, int>(initialStock);
        var allocations = state.Allocations.ToDictionary(item => (item.Customer, item.Request), item => item.Value);
        var before = JsonSerializer.Serialize(state);
        var result = operation(available, allocations, state.Records);
        var after = JsonSerializer.Serialize(new InventoryState(available,
            allocations.Select(item => new StoredAllocation(item.Key.Customer, item.Key.Request, item.Value)).ToArray(),
            state.Records));

        if (before != after)
        {
            using var update = new NpgsqlCommand(
                "UPDATE public.inventory SET state = @state WHERE id = 1", connection, transaction);
            update.Parameters.AddWithValue("state", NpgsqlDbType.Jsonb, after);
            update.ExecuteNonQuery();
        }

        transaction.Commit();
        return result;
    }

    private sealed record StoredAllocation(Guid Customer, Guid Request, Allocation Value);
    private sealed record InventoryState(Dictionary<string, int>? Available, StoredAllocation[] Allocations, WarehouseRecords Records);
}
