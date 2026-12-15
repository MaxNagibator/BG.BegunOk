using BG.BegunOk.Customers.Bll;
using BG.BegunOk.Customers.Dal;
using BG.BegunOk.Customers.Api;
using BG.BegunOk.Customers.Api.Endpoints;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var tokens = new AccessTokens(builder.Configuration);
var connectionString = builder.Configuration.GetConnectionString("Customers")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Customers.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<AddressRepository>();
builder.Services.AddSingleton<AddressService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = tokens.Validation;
});
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks().AddCheck<CustomersHealthCheck>("postgresql", timeout: TimeSpan.FromSeconds(3));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/healthz");
app.MapAddressEndpoints();
app.Run(app.Configuration["urls"] ?? "http://127.0.0.1:5105");

internal sealed class CustomersHealthCheck(AddressRepository addresses) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken)
    {
        await addresses.CheckSchemaAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
