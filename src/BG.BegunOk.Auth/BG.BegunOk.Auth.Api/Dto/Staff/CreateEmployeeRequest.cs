using BG.BegunOk.Auth.Business;

namespace BG.BegunOk.Auth.Api.Dto.Staff;

public sealed record CreateEmployeeRequest(string? Email, string? Password, string[]? Permissions, string? Login, EmployeeName? Name);
