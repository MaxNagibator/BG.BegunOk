using BG.BegunOk.Staff.Bll;

namespace BG.BegunOk.Staff.Api.Dto.Employees;

public sealed record UpdateEmployeePermissionsRequest(string[]? Permissions, EmployeeName? Name);
