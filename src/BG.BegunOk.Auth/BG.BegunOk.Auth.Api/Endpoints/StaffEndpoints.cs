using BG.BegunOk.Auth.Business;
using BG.BegunOk.Auth.Repo;

namespace BG.BegunOk.Auth.Api.Endpoints;

internal static class StaffEndpoints
{
    public static void MapStaffEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/staff").RequireAuthorization(policy =>
            policy.RequireClaim("account_type", Account.Employee).RequireClaim("permission", "staff.manage"));

        group.MapGet("/employees", async (PostgresAccountRepository accounts, CancellationToken ct) =>
            Results.Ok(await accounts.ListEmployeesAsync(ct)));
        group.MapPost("/employees", CreateAsync);
        group.MapPut("/employees/{id:guid}/permissions", SetPermissionsAsync);
    }

    private static async Task<IResult> CreateAsync(NewEmployee request, AccountService accounts, CancellationToken ct)
    {
        var result = await accounts.CreateEmployeeAsync(request.Email, request.Password, request.Permissions ?? [], ct);
        if (result.Account is { } employee)
            return Results.Created($"/api/staff/employees/{employee.Id}", new { employee.Id, employee.Email, employee.Permissions });

        return result.Error == AccountCreationError.EmailTaken
            ? Results.Conflict(new { message = "Этот email уже используется." })
            : Results.BadRequest(new { message = "Проверьте email, права и пароль (от 8 до 128 символов)." });
    }

    private static async Task<IResult> SetPermissionsAsync(Guid id, PermissionUpdate request,
        PostgresAccountRepository accounts, CancellationToken ct)
    {
        if (request.Permissions is null || request.Permissions.Any(permission => !EmployeePermissions.IsSupported(permission)))
            return Results.BadRequest(new { message = "Недопустимый список прав." });

        return await accounts.SetEmployeePermissionsAsync(id, request.Permissions.Distinct().ToArray(), ct)
            ? Results.NoContent() : Results.NotFound();
    }

    private sealed record NewEmployee(string? Email, string? Password, string[]? Permissions);
    private sealed record PermissionUpdate(string[]? Permissions);
}
