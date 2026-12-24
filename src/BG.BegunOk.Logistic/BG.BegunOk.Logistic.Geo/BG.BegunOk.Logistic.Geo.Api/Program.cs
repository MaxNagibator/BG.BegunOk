using System.Security.Cryptography;
using System.Text;
using BG.BegunOk.Logistic.Geo.Api.Clients;
using BG.BegunOk.Logistic.Geo.Api.Controllers;
using BG.BegunOk.Logistic.Geo.Api.Health;
using BG.BegunOk.Logistic.Geo.Api.Repositories;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var key = builder.Configuration["Geo:InternalKey"] ?? throw new InvalidOperationException("Set Geo__InternalKey.");
var database = builder.Configuration.GetConnectionString("Geo") ?? throw new InvalidOperationException("Set ConnectionStrings__Geo.");
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(database));
builder.Services.AddSingleton<GeoRepository>();
builder.Services.AddHealthChecks().AddCheck<GeoHealthCheck>("geo-database");
builder.Services.AddHttpClient<RouteProvider>(ConfigureMaps).RemoveAllLoggers();

var app = builder.Build();
app.MapHealthChecks("/healthz");
var internalApi = app.MapGroup("/internal/geo").AddEndpointFilter(AuthorizeAsync);
internalApi.MapPut("/couriers/{courierId:guid}/position", GeoEndpoints.SavePositionAsync);
internalApi.MapDelete("/couriers/{courierId:guid}/position", GeoEndpoints.DeletePositionAsync);
internalApi.MapPost("/route", GeoEndpoints.GetRouteAsync);
internalApi.MapPut("/destinations/{customerId:guid}/{orderId:guid}", GeoEndpoints.RegisterDestinationAsync);
internalApi.MapGet("/addresses", GeoEndpoints.SearchAddressesAsync);
internalApi.MapGet("/warehouse", GeoEndpoints.GetWarehouseAsync);
internalApi.MapPut("/warehouse", GeoEndpoints.SaveWarehouseAsync);
app.Run();

void ConfigureMaps(HttpClient client)
{
    client.BaseAddress = new Uri(builder.Configuration["Maps:Url"] ?? "https://api.openrouteservice.org/");
    client.Timeout = TimeSpan.FromSeconds(6);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json, application/geo+json");
}

async ValueTask<object?> AuthorizeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
{
    var supplied = context.HttpContext.Request.Headers["X-Geo-Key"].ToString();
    if (string.IsNullOrEmpty(key) ||
        !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(supplied)))
        return Results.Unauthorized();

    context.HttpContext.Response.Headers.CacheControl = "no-store";
    return await next(context);
}
