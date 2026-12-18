using BG.BegunOk.Auth.Business.Models;

namespace BG.BegunOk.Auth.Business;

public interface IAccountRepository
{
    Task<AccountIdentity?> FindIdentityAsync(Guid id, CancellationToken cancellationToken);
    Task<IEnumerable<EmployeeSummary>> ListEmployeesAsync(CancellationToken cancellationToken);
    Task<bool> SetEmployeeDisabledAsync(Guid id, bool disabled, CancellationToken cancellationToken);
    Task<bool> SetEmployeePermissionsAsync(Guid id, string[] permissions, CancellationToken cancellationToken,
        EmployeeName? name = null);
    Task<Account?> FindAsync(string email, CancellationToken cancellationToken);
    Task<bool> CreateAsync(Account account, CancellationToken cancellationToken);
    Task<bool> UpdateFullNameAsync(Guid accountId, string fullName, CancellationToken cancellationToken);
}

public interface IPasswordHashes
{
    string Hash(Account account, string password);
    bool Verify(Account account, string password);
}
