using System.Text.Json;

namespace BG.BegunOk.Staff.Bll.Services;

public sealed class EmployeeService(IEmployeeRepository repository, IEmployeeAccounts accounts)
{
    public async Task<(AuthResult Result, Employee[] Employees)> ListAsync(string authorization, CancellationToken ct)
    {
        var (result, remote) = await accounts.ListAsync(authorization, ct);
        if (!result.Succeeded)
            return (result, []);

        var cards = await repository.ImportAndListAsync(remote, ct);
        var credentials = remote.ToDictionary(account => account.Id);
        return (result, cards.Select(card =>
        {
            credentials.TryGetValue(card.Id, out var account);
            return new Employee(card.Id, card.Email, account?.Permissions ?? [], account?.Login, card.Disabled, account?.Name);
        }).ToArray());
    }

    public async Task<(AuthResult Result, Employee? Employee)> CreateAsync(
        string authorization, JsonElement body, CancellationToken ct)
    {
        var (result, account) = await accounts.CreateAsync(authorization, body, ct);
        if (result.StatusCode != 201)
            return (result, null);

        if (account is null)
            throw new InvalidOperationException("Auth returned an empty account.");
        await repository.ImportAsync(account, ct);
        return (result, account);
    }

    public Task<AuthResult> SetPermissionsAsync(string authorization, Guid id, JsonElement body, CancellationToken ct) =>
        accounts.SetPermissionsAsync(authorization, id, body, ct);

    public Task<AuthResult> SetStatusAsync(string authorization, Guid id, EmployeeStatus status, CancellationToken ct) =>
        repository.SetStatusAsync(id, status.Disabled, () => accounts.SetStatusAsync(authorization, id, status, ct), ct);
}
