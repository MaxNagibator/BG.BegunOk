using BG.BegunOk.Staff.Api.Dto.Employees;
using BG.BegunOk.Staff.Bll.Services;
using System.Text.Json;
using BG.BegunOk.Staff.Bll;

namespace BG.BegunOk.Staff.Api.Controllers;

public static class EmployeesController
{
    public static void MapEmployeesController(this IEndpointRouteBuilder endpoints)
    {
        var staff = endpoints.MapGroup("/api/staff/employees").RequireAuthorization(policy =>
            policy.RequireClaim("account_type", "employee").RequireClaim("permission", "staff.manage"));
        staff.MapGet("", ListAsync);
        staff.MapPost("", CreateAsync);
        staff.MapPut("/{id:guid}/permissions", SetPermissionsAsync);
        staff.MapPut("/{id:guid}/status", SetStatusAsync);
    }

    private static async Task<IResult> ListAsync(HttpContext http, EmployeeService service, CancellationToken ct)
    {
        var (result, employees) = await service.ListAsync(http.Request.Headers.Authorization.ToString(), ct);
        return result.Succeeded ? Results.Ok(employees) : Forward(result);
    }

    private static async Task<IResult> CreateAsync(CreateEmployeeRequest body, HttpContext http, EmployeeService service, CancellationToken ct)
    {
        var (result, employee) = await service.CreateAsync(http.Request.Headers.Authorization.ToString(), JsonSerializer.SerializeToElement(body, JsonSerializerOptions.Web), ct);
        return employee is null ? Forward(result) : Results.Created($"/api/staff/employees/{employee.Id}", employee);
    }

    private static async Task<IResult> SetPermissionsAsync(Guid id, UpdateEmployeePermissionsRequest body, HttpContext http,
        EmployeeService service, CancellationToken ct) =>
        Forward(await service.SetPermissionsAsync(http.Request.Headers.Authorization.ToString(), id, JsonSerializer.SerializeToElement(body, JsonSerializerOptions.Web), ct));

    private static async Task<IResult> SetStatusAsync(Guid id, UpdateEmployeeStatusRequest status, HttpContext http,
        EmployeeService service, CancellationToken ct) =>
        Forward(await service.SetStatusAsync(http.Request.Headers.Authorization.ToString(), id, new EmployeeStatus(status.Disabled), ct));

    private static IResult Forward(AuthResult result)
    {
        if (result.StatusCode >= 500)
            return Results.Json(new { message = "Сервис учётных записей недоступен." }, statusCode: 503);

        return result.Body.Length == 0 ? Results.StatusCode(result.StatusCode)
            : Results.Content(result.Body, "application/json", statusCode: result.StatusCode);
    }
}
