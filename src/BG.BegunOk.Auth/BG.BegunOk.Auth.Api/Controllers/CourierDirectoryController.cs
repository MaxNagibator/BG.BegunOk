using BG.BegunOk.Auth.Business;
using BG.BegunOk.Auth.Business.Services;

namespace BG.BegunOk.Auth.Api.Controllers;

/// <summary>
/// Отдаёт диспетчеру список действующих курьеров.
/// </summary>
public static class CourierDirectoryController
{
    public static void MapCourierDirectory(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/auth/logistics/couriers", GetCouriersAsync)
            .RequireAuthorization(policy => policy.RequireClaim("account_type", Account.Employee)
                .RequireClaim("permission", EmployeePermissions.LogisticManage));
    }

    private static async Task<IResult> GetCouriersAsync(AccountDirectoryService accounts, CancellationToken ct)
    {
        var employees = await accounts.GetEmployeesAsync(ct);
        return Results.Ok(employees
            .Where(employee => !employee.Disabled && employee.Permissions.Contains(EmployeePermissions.LogisticCourier))
            .Select(employee => new { employee.Id, Label = employee.Login ?? employee.Email }));
    }
}
