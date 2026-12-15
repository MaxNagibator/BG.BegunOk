using System.Text.Json;

namespace BG.BegunOk.Staff.Bll;

public interface IEmployeeAccounts
{
    Task<(AuthResult Result, Employee[] Accounts)> ListAsync(string authorization, CancellationToken ct);
    Task<(AuthResult Result, Employee? Account)> CreateAsync(string authorization, JsonElement body, CancellationToken ct);
    Task<AuthResult> SetPermissionsAsync(string authorization, Guid id, JsonElement body, CancellationToken ct);
    Task<AuthResult> SetStatusAsync(string authorization, Guid id, EmployeeStatus status, CancellationToken ct);
}
