namespace BG.BegunOk.Auth.Business.Models;

public sealed record EmployeeSummary(Guid Id, string Email, string[] Permissions, string? Login, bool Disabled, EmployeeName Name);
