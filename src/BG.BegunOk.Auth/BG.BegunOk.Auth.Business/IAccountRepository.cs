namespace BG.BegunOk.Auth.Business;

public interface IAccountRepository
{
    Task<Account?> FindAsync(string email, CancellationToken cancellationToken);
    Task<bool> CreateAsync(Account account, CancellationToken cancellationToken);
    Task<bool> UpdateFullNameAsync(Guid accountId, string fullName, CancellationToken cancellationToken);
}

public interface IPasswordHashes
{
    string Hash(Account account, string password);
    bool Verify(Account account, string password);
}
