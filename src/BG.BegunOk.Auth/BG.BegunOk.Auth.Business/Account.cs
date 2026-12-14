namespace BG.BegunOk.Auth.Business;

public sealed record Account(Guid Id, string Email, string PasswordHash, string AccountType, string[] Permissions, string? FullName = null, string? Login = null)
{
    public const string Customer = "customer";
    public const string Employee = "employee";
}

public static class EmployeePermissions
{
    public const string Orders = "orders.manage";
    public const string Warehouse = "warehouse.manage";

    public static bool IsSupported(string permission) => permission is Orders or Warehouse;
}
