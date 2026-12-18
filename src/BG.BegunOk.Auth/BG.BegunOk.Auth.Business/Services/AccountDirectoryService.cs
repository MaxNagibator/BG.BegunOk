using BG.BegunOk.Auth.Business.Models;

namespace BG.BegunOk.Auth.Business.Services;

public sealed class AccountDirectoryService(IAccountRepository accounts)
{
    public Task<AccountIdentity?> GetIdentityAsync(Guid id, CancellationToken cancellationToken)
    {
        return accounts.FindIdentityAsync(id, cancellationToken);
    }

    public Task<bool> UpdateProfileAsync(Guid id, string fullName, CancellationToken cancellationToken)
    {
        return accounts.UpdateFullNameAsync(id, fullName, cancellationToken);
    }

    public Task<IEnumerable<EmployeeSummary>> GetEmployeesAsync(CancellationToken cancellationToken)
    {
        return accounts.ListEmployeesAsync(cancellationToken);
    }

    public Task<bool> UpdateEmployeeStatusAsync(Guid id, bool disabled, CancellationToken cancellationToken)
    {
        return accounts.SetEmployeeDisabledAsync(id, disabled, cancellationToken);
    }

    public Task<bool> UpdateEmployeePermissionsAsync(Guid id, string[] permissions, EmployeeName? name,
        CancellationToken cancellationToken)
    {
        return accounts.SetEmployeePermissionsAsync(id, permissions.Distinct().ToArray(), cancellationToken, name);
    }
}
