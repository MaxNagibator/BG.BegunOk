using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BG.BegunOk.Staff.Api;
using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var tokens = new AccessTokens(builder.Configuration);
var connectionString = builder.Configuration.GetConnectionString("Staff")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Staff.");
var authKey = builder.Configuration["Staff:AuthKey"]
    ?? throw new InvalidOperationException("Set Staff__AuthKey.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddHttpClient("auth", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Staff:AuthUrl"] ?? "http://127.0.0.1:5101");
    client.DefaultRequestHeaders.Add("X-Staff-Key", authKey);
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = tokens.Validation;
});
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks().AddCheck<StaffHealthCheck>("postgresql", timeout: TimeSpan.FromSeconds(3));

var app = builder.Build();
app.MapHealthChecks("/healthz");
var staff = app.MapGroup("/api/staff/employees").RequireAuthorization(policy =>
    policy.RequireClaim("account_type", "employee").RequireClaim("permission", "staff.manage"));
staff.MapGet("", async (HttpContext http, IHttpClientFactory clients, NpgsqlDataSource db, CancellationToken ct) =>
{
    using var response = await SendAsync(http, clients, HttpMethod.Get, "", null, ct);
    if (!response.IsSuccessStatusCode)
        return await ForwardAsync(response, ct);

    var accounts = await response.Content.ReadFromJsonAsync<Employee[]>(cancellationToken: ct) ?? [];
    await using var connection = await db.OpenConnectionAsync(ct);
    await using var transaction = await connection.BeginTransactionAsync(ct);
    foreach (var account in accounts)
        await ImportAsync(connection, account, transaction, ct);
    var cards = await connection.QueryAsync<EmployeeCard>(new CommandDefinition(
        "SELECT id, email, disabled FROM public.employees ORDER BY email", transaction: transaction, cancellationToken: ct));
    await transaction.CommitAsync(ct);
    var credentials = accounts.ToDictionary(account => account.Id);
    return Results.Ok(cards.Select(card =>
    {
        credentials.TryGetValue(card.Id, out var account);
        return new Employee(card.Id, card.Email, account?.Permissions ?? [], account?.Login, card.Disabled, account?.Name);
    }));
});

staff.MapPost("", async (JsonElement body, HttpContext http, IHttpClientFactory clients,
    NpgsqlDataSource db, CancellationToken ct) =>
{
    using var response = await SendAsync(http, clients, HttpMethod.Post, "", body, ct);
    if (response.StatusCode != HttpStatusCode.Created)
        return await ForwardAsync(response, ct);

    var account = await response.Content.ReadFromJsonAsync<Employee>(cancellationToken: ct)
        ?? throw new InvalidOperationException("Auth returned an empty account.");
    await using var connection = await db.OpenConnectionAsync(ct);
    await ImportAsync(connection, account, null, ct);
    return Results.Created($"/api/staff/employees/{account.Id}", account);
});

staff.MapPut("/{id:guid}/permissions", async (Guid id, JsonElement body, HttpContext http,
    IHttpClientFactory clients, CancellationToken ct) =>
{
    using var response = await SendAsync(http, clients, HttpMethod.Put, $"/{id}/permissions", body, ct);
    return await ForwardAsync(response, ct);
});

staff.MapPut("/{id:guid}/status", async (Guid id, EmployeeStatus status, HttpContext http,
    IHttpClientFactory clients, NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var connection = await db.OpenConnectionAsync(ct);
    await using var transaction = await connection.BeginTransactionAsync(ct);
    var found = await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
        "SELECT id FROM public.employees WHERE id = @Id FOR UPDATE", new { Id = id }, transaction, cancellationToken: ct));
    if (found is null)
        return Results.NotFound();

    using var response = await SendAsync(http, clients, HttpMethod.Put, $"/{id}/status", status, ct);
    if (!response.IsSuccessStatusCode)
        return await ForwardAsync(response, ct);

    await connection.ExecuteAsync(new CommandDefinition(
        "UPDATE public.employees SET disabled = @Disabled WHERE id = @Id",
        new { Id = id, status.Disabled }, transaction, cancellationToken: ct));
    await transaction.CommitAsync(ct);
    return Results.NoContent();
});

app.Run(app.Configuration["urls"] ?? "http://127.0.0.1:5106");

static async Task<HttpResponseMessage> SendAsync(HttpContext http, IHttpClientFactory clients,
    HttpMethod method, string path, object? body, CancellationToken ct)
{
    using var request = new HttpRequestMessage(method, "/internal/staff/employees" + path);
    request.Headers.TryAddWithoutValidation("Authorization", http.Request.Headers.Authorization.ToString());
    if (body is not null)
        request.Content = JsonContent.Create(body);
    try
    {
        return await clients.CreateClient("auth").SendAsync(request, ct);
    }
    catch (HttpRequestException)
    {
        return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
    }
    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
    {
        return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
    }
}

static async Task<IResult> ForwardAsync(HttpResponseMessage response, CancellationToken ct)
{
    var status = (int)response.StatusCode;
    if (status >= 500)
        return Results.Json(new { message = "Сервис учётных записей недоступен." }, statusCode: 503);
    var content = await response.Content.ReadAsStringAsync(ct);
    return content.Length == 0 ? Results.StatusCode(status) : Results.Content(content, "application/json", statusCode: status);
}

static Task ImportAsync(NpgsqlConnection connection, Employee account, NpgsqlTransaction? transaction,
    CancellationToken ct) => connection.ExecuteAsync(new CommandDefinition("""
    INSERT INTO public.employees (id, email, disabled) VALUES (@Id, @Email, @Disabled)
    ON CONFLICT (id) DO NOTHING
    """, account, transaction, cancellationToken: ct));

internal sealed record Employee(Guid Id, string Email, string[] Permissions, string? Login, bool Disabled, EmployeeName? Name);
internal sealed record EmployeeName(string? LastName, string? FirstName, string? MiddleName);
internal sealed record EmployeeCard(Guid Id, string Email, bool Disabled);
internal sealed record EmployeeStatus(bool Disabled);

internal sealed class StaffHealthCheck(NpgsqlDataSource db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct)
    {
        await using var command = db.CreateCommand("SELECT id, email, disabled FROM public.employees LIMIT 0");
        await command.ExecuteNonQueryAsync(ct);
        return HealthCheckResult.Healthy();
    }
}
