using BG.BegunOk.Auth.Business.Services;
using BG.BegunOk.Auth.Api.Controllers;
using System.Threading.RateLimiting;
using BG.BegunOk.Auth.Api;
using BG.BegunOk.Auth.Business;
using BG.BegunOk.Auth.Repo;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Npgsql;

var creatingEmployee = args.FirstOrDefault() is "create-employee" or "create-local-admin";
var builder = WebApplication.CreateBuilder(creatingEmployee ? [] : args);
var connectionString = builder.Configuration.GetConnectionString("Auth")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Auth to the Auth PostgreSQL connection string.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<PostgresAccountRepository>();
builder.Services.AddSingleton<IAccountRepository>(services => services.GetRequiredService<PostgresAccountRepository>());
builder.Services.AddSingleton<IPasswordHashes, PasswordHashes>();
builder.Services.AddSingleton<AccountService>();
builder.Services.AddSingleton<AccountDirectoryService>();
builder.Services.AddHttpClient<EmployeeMail>(client => client.Timeout = TimeSpan.FromSeconds(3));
builder.Services.AddSingleton<AccessTokens>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<AccessTokens>((options, tokens) =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = tokens.Validation;
    });
builder.Services.AddAuthorization();

builder.Services.AddHealthChecks().AddCheck<AuthDatabaseHealthCheck>("postgresql", timeout: TimeSpan.FromSeconds(3));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("credentials", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();
if (creatingEmployee)
{
    await using (app)
        return await EmployeeProvisioning.RunAsync(args, app.Configuration, app.Services.GetRequiredService<AccountService>());
}

app.Services.GetRequiredService<AccessTokens>();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/healthz");
app.MapAuthController();
app.MapStaffController();
app.MapCourierDirectory();
app.MapPickerDirectory();
await app.RunAsync(app.Configuration["urls"] ?? "http://127.0.0.1:5101");
return 0;

public partial class Program;
