namespace BG.BegunOk.Staff.Bll;

public sealed record Employee(Guid Id, string Email, string[] Permissions, string? Login, bool Disabled, EmployeeName? Name);
public sealed record EmployeeName(string? LastName, string? FirstName, string? MiddleName);
public sealed record EmployeeCard(Guid Id, string Email, bool Disabled);
public sealed record EmployeeStatus(bool Disabled);

public sealed record AuthResult(int StatusCode, string Body = "")
{
    public bool Succeeded => StatusCode is >= 200 and < 300;
}
