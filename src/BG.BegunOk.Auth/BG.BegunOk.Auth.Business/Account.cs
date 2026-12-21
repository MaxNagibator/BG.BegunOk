namespace BG.BegunOk.Auth.Business;

public sealed record Account(Guid Id, string Email, string PasswordHash, string AccountType, string[] Permissions, string? FullName = null, string? Login = null, EmployeeName? Name = null)
{
    public const string Customer = "customer";
    public const string Employee = "employee";
}

public sealed record EmployeeName(string? LastName, string? FirstName, string? MiddleName)
{
    public EmployeeName Trimmed() => new(Normalize(LastName), Normalize(FirstName), Normalize(MiddleName));

    public bool IsValid() => Valid(LastName) && Valid(FirstName) && Valid(MiddleName);

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool Valid(string? value) =>
        value is null || (value.Length <= 80 && !value.Any(char.IsControl));
}

public static class EmployeePermissions
{
    public const string Orders = "orders.manage";
    /// <summary>
    /// Разрешает управление товарами и ценами каталога заказов.
    /// </summary>
    public const string OrdersCatalog = "orders.catalog.manage";

    /// <summary>
    /// Разрешает диспетчеризацию доставок.
    /// </summary>
    public const string LogisticManage = "logistic.manage";

    /// <summary>
    /// Разрешает брать и завершать доставки.
    /// </summary>
    public const string LogisticCourier = "logistic.courier";

    /// <summary>
    /// Разрешает собирать заказы и отмечать готовность к доставке.
    /// </summary>
    public const string LogisticPicker = "logistic.picker";

    public const string Warehouse = "warehouse.manage";

    public static bool IsSupported(string permission) => permission is Orders or OrdersCatalog or Warehouse or LogisticManage or LogisticCourier or LogisticPicker;
}
