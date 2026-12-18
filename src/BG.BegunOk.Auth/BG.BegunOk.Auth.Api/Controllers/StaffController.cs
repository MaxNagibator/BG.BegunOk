using BG.BegunOk.Auth.Business.Services;
using BG.BegunOk.Auth.Api.Dto.Staff;
using BG.BegunOk.Auth.Business;

namespace BG.BegunOk.Auth.Api.Controllers;

public static class StaffController
{
    public static void MapStaffController(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/internal/staff").RequireAuthorization(policy =>
            policy.RequireClaim("account_type", Account.Employee).RequireClaim("permission", "staff.manage"));

        group.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var expected = http.RequestServices.GetRequiredService<IConfiguration>()["Staff:AuthKey"];
            var provided = http.Request.Headers["X-Staff-Key"].ToString();
            if (string.IsNullOrEmpty(expected) || !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(expected), System.Text.Encoding.UTF8.GetBytes(provided)))
                return Results.NotFound();
            return await next(context);
        });

        group.MapPut("/employees/{id:guid}/status", UpdateStatusAsync);
        group.MapGet("/employees", GetEmployeesAsync);
        group.MapPost("/employees", CreateAsync);
        group.MapPut("/employees/{id:guid}/permissions", SetPermissionsAsync);
    }

    private static async Task<IResult> GetEmployeesAsync(AccountDirectoryService accounts, CancellationToken ct)
    {
        return Results.Ok(await accounts.GetEmployeesAsync(ct));
    }

    private static async Task<IResult> UpdateStatusAsync(Guid id, UpdateEmployeeStatusRequest status,
        AccountDirectoryService accounts, CancellationToken ct)
    {
        return await accounts.UpdateEmployeeStatusAsync(id, status.Disabled, ct) ? Results.NoContent() : Results.NotFound();
    }

    private static async Task<IResult> CreateAsync(CreateEmployeeRequest request, AccountService accounts, EmployeeMail mail, CancellationToken ct)
    {
        var name = request.Name?.Trimmed();
        if (name is not null && !name.IsValid()) return InvalidName();

        var result = await accounts.CreateEmployeeAsync(request.Email, request.Password, request.Permissions ?? [], ct, request.Login, name);
        if (result.Account is { } employee)
        {
            await mail.SendWelcomeAsync(employee.Email);
            return Results.Created($"/internal/staff/employees/{employee.Id}", new { employee.Id, employee.Email, employee.Permissions, employee.Login, employee.Name });
        }

        return result.Error == AccountCreationError.EmailTaken
            ? Results.Conflict(new { message = "Этот email или логин уже используется." })
            : result.Error == AccountCreationError.InvalidLogin
                ? Results.BadRequest(new { message = "В логине допускается до 64 латинских букв, цифр, точек, дефисов и подчёркиваний." })
                : Results.BadRequest(new { message = "Проверьте email, права и пароль (от 8 до 128 символов)." });
    }

    private static async Task<IResult> SetPermissionsAsync(Guid id, UpdateEmployeePermissionsRequest request,
        AccountDirectoryService accounts, CancellationToken ct)
    {
        if (request.Permissions is null || request.Permissions.Any(permission => !EmployeePermissions.IsSupported(permission)))
            return Results.BadRequest(new { message = "Недопустимый список прав." });

        var name = request.Name?.Trimmed();
        if (name is not null && !name.IsValid()) return InvalidName();

        return await accounts.UpdateEmployeePermissionsAsync(id, request.Permissions, name, ct)
            ? Results.NoContent() : Results.NotFound();
    }

    private static IResult InvalidName() => Results.BadRequest(new { message = "В каждом поле ФИО допускается до 80 символов." });

}
