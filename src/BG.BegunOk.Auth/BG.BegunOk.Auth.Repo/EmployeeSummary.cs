using BG.BegunOk.Auth.Business;

namespace BG.BegunOk.Auth.Repo;

public sealed record EmployeeSummary(Guid Id, string Email, string[] Permissions, string? Login, bool Disabled, EmployeeName Name);
