using BG.BegunOk.Auth.Business;

namespace BG.BegunOk.Auth.Api.Dto.Staff;

public sealed record UpdateEmployeePermissionsRequest(string[]? Permissions, EmployeeName? Name);
