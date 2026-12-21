using System.Security.Cryptography;
using System.Text;
using BG.BegunOk.Auth.Business;
using BG.BegunOk.Auth.Business.Services;

namespace BG.BegunOk.Auth.Api.Controllers;

/// <summary>
/// Возвращает сервису логистики идентификаторы действующих сборщиков.
/// </summary>
public static class PickerDirectoryController
{
    public static void MapPickerDirectory(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/internal/logistics/pickers", GetPickersAsync);
    }

    private static async Task<IResult> GetPickersAsync(HttpContext context, IConfiguration configuration,
        AccountDirectoryService accounts, CancellationToken ct)
    {
        var key = configuration["Logistic:DirectoryKey"];
        if (string.IsNullOrEmpty(key) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key),
                Encoding.UTF8.GetBytes(context.Request.Headers["X-Logistic-Directory-Key"].ToString())))
            return Results.Unauthorized();

        var employees = await accounts.GetEmployeesAsync(ct);
        return Results.Ok(employees
            .Where(employee => !employee.Disabled && employee.Permissions.Contains(EmployeePermissions.LogisticPicker))
            .Select(employee => employee.Id));
    }
}
