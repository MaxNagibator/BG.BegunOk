using BG.BegunOk.WareHouse.Bll;
using BG.BegunOk.WareHouse.Repo;
using Microsoft.AspNetCore.Authentication.JwtBearer;

var builder = WebApplication.CreateBuilder(args);
var initialStock = builder.Configuration.GetSection("Stock").Get<Dictionary<string, int>>() ?? [];
if (initialStock.Values.Any(quantity => quantity < 0))
    throw new InvalidOperationException("Stock quantities must be non-negative.");

var connectionString = builder.Configuration.GetConnectionString("Warehouse")
    ?? throw new InvalidOperationException("ConnectionStrings:Warehouse is required.");
builder.Services.AddSingleton(_ => Npgsql.NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<PostgresInventoryRepository>(services =>
    new(services.GetRequiredService<Npgsql.NpgsqlDataSource>(), initialStock));
builder.Services.AddSingleton<IInventoryRepository>(services => services.GetRequiredService<PostgresInventoryRepository>());
builder.Services.AddSingleton<Inventory>();
builder.Services.AddHealthChecks().AddCheck<WarehouseDatabaseHealthCheck>("warehouse-db");
var tokens = new AccessTokens(builder.Configuration);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = tokens.Validation;
});
builder.Services.AddAuthorization(options => options.AddPolicy("warehouse.manage",
    policy => policy.RequireAuthenticatedUser().RequireClaim("account_type", "employee")
        .RequireClaim("permission", "warehouse.manage")));
var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/healthz");
app.MapWarehouseEndpoints();
app.MapPut("/stock/{customerId:guid}/{requestId:guid}", (
    Guid customerId, Guid requestId, StockRequest request, Inventory inventory) =>
{
    if (customerId == Guid.Empty || requestId == Guid.Empty || request.Items is not { Count: > 0 } ||
        request.Items.Any(line => string.IsNullOrWhiteSpace(line.Key) || line.Value <= 0))
        return Results.BadRequest();

    return inventory.Allocate((customerId, requestId), request.Items, request.Checkout)
        ? Results.NoContent() : Results.Conflict();
});
app.Run(app.Configuration["urls"] ?? "http://127.0.0.1:5103");

internal sealed record StockRequest(Dictionary<string, int>? Items, bool Checkout);
