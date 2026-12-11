namespace BG.BegunOk.Auth.Business;

public interface IAccountRepository
{
    Task<Account?> FindAsync(string email, CancellationToken cancellationToken);
    Task<bool> CreateAsync(Account account, CancellationToken cancellationToken);
    Task<bool> UpdateFullNameAsync(Guid accountId, string fullName, CancellationToken cancellationToken);
    Task<string[]> ListAddressesAsync(Guid accountId, CancellationToken cancellationToken);
    Task<bool> AddAddressAsync(Guid accountId, string address, CancellationToken cancellationToken);
    Task RemoveAddressAsync(Guid accountId, string address, CancellationToken cancellationToken);
}

public interface IPasswordHashes
{
    string Hash(Account account, string password);
    bool Verify(Account account, string password);
}
