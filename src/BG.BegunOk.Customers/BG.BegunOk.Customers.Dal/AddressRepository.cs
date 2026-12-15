using Dapper;
using Npgsql;

namespace BG.BegunOk.Customers.Dal;

public sealed class AddressRepository(NpgsqlDataSource dataSource)
{
    public async Task<string[]> ListAddressesAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var addresses = await connection.QueryAsync<string>(new CommandDefinition(
            "SELECT address FROM public.delivery_addresses WHERE user_id = @AccountId ORDER BY address",
            new { AccountId = accountId }, cancellationToken: cancellationToken));
        return addresses.ToArray();
    }

    public async Task AddAddressAsync(Guid accountId, string address, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO public.delivery_addresses (user_id, address)
            VALUES (@AccountId, @Address)
            ON CONFLICT (user_id, address) DO NOTHING
            """, new { AccountId = accountId, Address = address }, cancellationToken: cancellationToken));
    }

    public async Task RemoveAddressAsync(Guid accountId, string address, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM public.delivery_addresses WHERE user_id = @AccountId AND address = @Address",
            new { AccountId = accountId, Address = address }, cancellationToken: cancellationToken));
    }

    public async Task CheckSchemaAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            "SELECT user_id, address FROM public.delivery_addresses LIMIT 0");
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
