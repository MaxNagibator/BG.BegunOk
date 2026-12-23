using BG.BegunOk.Logistic.Api;
using BG.BegunOk.Logistic.Api.Controllers;
using BG.BegunOk.Logistic.Bll.Services;
using BG.BegunOk.Logistic.Repo.Repositories;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var tokens = new AccessTokens(builder.Configuration);
var connectionString = builder.Configuration.GetConnectionString("Logistic")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Logistic.");
var intakeKey = builder.Configuration["Logistic:IngressKey"]
    ?? throw new InvalidOperationException("Set Logistic__IngressKey.");
var expectedKey = SHA256.HashData(Encoding.UTF8.GetBytes(intakeKey));
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<PostgresDeliveryRepository>();
builder.Services.AddSingleton<PostgresTrackingRepository>();
builder.Services.AddHttpClient<GeoClient>(ConfigureGeo).RemoveAllLoggers();
builder.Services.AddSingleton<DeliveryService>();
builder.Services.AddHealthChecks().AddCheck<DeliveryHealthCheck>("deliveries");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = tokens.Validation;
});
builder.Services.AddAuthorization(options => options.AddPolicy("orders.manage", policy =>
    policy.RequireAuthenticatedUser().RequireClaim("account_type", "employee")
        .RequireClaim("permission", "orders.manage")));

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in new[] { "logistic.manage", "logistic.courier", "logistic.picker" })
        options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser()
            .RequireClaim("account_type", "employee").RequireClaim("permission", permission)
            .RequireAssertion(context => Guid.TryParse(context.User.FindFirstValue("sub"), out var id) && id != Guid.Empty));
});
builder.Services.AddHttpClient("auth", ConfigureAuth);
builder.Services.AddSingleton<PickerDirectoryClient>();

void ConfigureAuth(HttpClient client)
{
    client.BaseAddress = new Uri(builder.Configuration["Auth:Url"] ?? "http://127.0.0.1:5101");
    client.Timeout = TimeSpan.FromSeconds(5);
}

void ConfigureGeo(HttpClient client)
{
    client.BaseAddress = new Uri(builder.Configuration["Geo:Url"] ?? "http://127.0.0.1:5110/");
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json, application/geo+json");
}

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/healthz");
DeliveriesController.MapRoutes(app, expectedKey);
DispatchController.MapRoutes(app);
PickingController.MapRoutes(app);
TrackingController.MapRoutes(app);
app.Run(app.Configuration["urls"] ?? "http://127.0.0.1:5104");

public partial class Program;
