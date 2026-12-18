using BG.BegunOk.Customers.Dal;

namespace BG.BegunOk.Customers.Bll.Services;

public sealed class AddressService(AddressRepository addresses)
{
    public Task<string[]> ListAddressesAsync(Guid accountId, CancellationToken cancellationToken) =>
        addresses.ListAddressesAsync(accountId, cancellationToken);

    public async Task<string?> AddAddressAsync(Guid accountId, string? input, CancellationToken cancellationToken)
    {
        var address = input?.Trim();
        if (address is not { Length: >= 5 and <= 240 } || address.Any(char.IsControl))
            return null;

        await addresses.AddAddressAsync(accountId, address, cancellationToken);
        return address;
    }

    public Task RemoveAddressAsync(Guid accountId, string address, CancellationToken cancellationToken) =>
        addresses.RemoveAddressAsync(accountId, address, cancellationToken);
}
