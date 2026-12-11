using System.Net.Mail;

namespace BG.BegunOk.Auth.Business;

public sealed class AccountService(IAccountRepository accounts, IPasswordHashes hashes)
{
    public Task<AccountCreation> RegisterCustomerAsync(string? email, string? password, CancellationToken cancellationToken) =>
        CreateAsync(email, password, Account.Customer, [], cancellationToken);

    public Task<AccountCreation> CreateEmployeeAsync(string? email, string? password, string[] permissions,
        CancellationToken cancellationToken)
    {
        if (permissions.Any(permission => !EmployeePermissions.IsSupported(permission)))
            return Task.FromResult(new AccountCreation(null, AccountCreationError.InvalidPermissions));

        return CreateAsync(email, password, Account.Employee, permissions.Distinct(StringComparer.Ordinal).ToArray(),
            cancellationToken);
    }

    public async Task<bool> CreateLocalAdminAsync(CancellationToken cancellationToken)
    {
        var account = new Account(Guid.NewGuid(), "admin", "", Account.Employee,
            [EmployeePermissions.Orders, EmployeePermissions.Warehouse, "staff.manage"]);
        return await accounts.CreateAsync(account with { PasswordHash = hashes.Hash(account, "admin") }, cancellationToken);
    }

    public async Task<Account?> AuthenticateAsync(string? email, string? password, CancellationToken cancellationToken)
    {
        email = email?.Trim();
        if (email is not { Length: > 0 and <= 254 } || password is not { Length: <= 128 })
            return null;

        var account = await accounts.FindAsync(email, cancellationToken);
        return account is not null && hashes.Verify(account, password) ? account : null;
    }

    private async Task<AccountCreation> CreateAsync(string? email, string? password, string type, string[] permissions,
        CancellationToken cancellationToken)
    {
        email = email?.Trim();
        if (email is null or { Length: > 254 } ||
            !MailAddress.TryCreate(email, out var address) || address.Address != email ||
            password is not { Length: >= 8 and <= 128 })
            return new AccountCreation(null, AccountCreationError.InvalidCredentials);

        var account = new Account(Guid.NewGuid(), email, "", type, permissions);
        account = account with { PasswordHash = hashes.Hash(account, password) };
        return await accounts.CreateAsync(account, cancellationToken)
            ? new AccountCreation(account, null)
            : new AccountCreation(null, AccountCreationError.EmailTaken);
    }
}

public sealed record AccountCreation(Account? Account, AccountCreationError? Error);
public enum AccountCreationError { InvalidCredentials, InvalidPermissions, EmailTaken }
