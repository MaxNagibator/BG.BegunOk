using BG.BegunOk.Staff.Bll;

namespace BG.BegunOk.Staff.Api.Dto.Employees;

public sealed record CreateEmployeeRequest(string? Email, string? Password, string[]? Permissions, string? Login, EmployeeName? Name);
