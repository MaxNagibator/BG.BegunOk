using System.Text.Json;
using BG.BegunOk.Staff.Bll;

namespace BG.BegunOk.Staff.Api.IntegrationTests;

public sealed class TestEmployeeAccounts : IEmployeeAccounts
{
    public static readonly Guid ExistingId = Guid.NewGuid();
    private Employee existing = new(ExistingId, "existing@example.test", [], null, false, null);

    public Task<(AuthResult Result, Employee[] Accounts)> ListAsync(string authorization, CancellationToken ct)
    {
        return Task.FromResult<(AuthResult, Employee[])>((new AuthResult(200), [existing]));
    }

    public Task<(AuthResult Result, Employee? Account)> CreateAsync(string authorization, JsonElement body, CancellationToken ct)
    {
        var employee = new Employee(Guid.NewGuid(), body.GetProperty("email").GetString()!, [], null, false, null);
        return Task.FromResult<(AuthResult, Employee?)>((new AuthResult(201), employee));
    }

    public Task<AuthResult> SetPermissionsAsync(string authorization, Guid id, JsonElement body, CancellationToken ct)
    {
        return Task.FromResult(new AuthResult(id == ExistingId ? 204 : 404));
    }

    public Task<AuthResult> SetStatusAsync(string authorization, Guid id, EmployeeStatus status, CancellationToken ct)
    {
        if (id != ExistingId)
            return Task.FromResult(new AuthResult(404));

        existing = existing with { Disabled = status.Disabled };
        return Task.FromResult(new AuthResult(204));
    }
}
