using BG.BegunOk.Auth.Business;
using Microsoft.AspNetCore.Identity;

namespace BG.BegunOk.Auth.Api;

internal sealed class PasswordHashes : IPasswordHashes
{
    private readonly PasswordHasher<Account> hasher = new();

    public string Hash(Account account, string password) => hasher.HashPassword(account, password);

    public bool Verify(Account account, string password) =>
        hasher.VerifyHashedPassword(account, account.PasswordHash, password) != PasswordVerificationResult.Failed;
}
