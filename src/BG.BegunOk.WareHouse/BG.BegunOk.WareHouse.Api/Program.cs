using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using BG.BegunOk.WareHouse.Bll.Services;
using BG.BegunOk.WareHouse.Api;
using BG.BegunOk.WareHouse.Api.Controllers;
using BG.BegunOk.WareHouse.Bll;
using BG.BegunOk.WareHouse.Repo;
using BG.BegunOk.WareHouse.Repo.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddJsonConsole();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(ConfigureSwagger);
var initialStock = builder.Configuration.GetSection("Stock").Get<Dictionary<string, int>>() ?? [];
foreach (var quantity in initialStock.Values)
{
    if (quantity < 0)
        throw new InvalidOperationException("Stock quantities must be non-negative.");
}

var connectionString = builder.Configuration.GetConnectionString("Warehouse")
    ?? throw new InvalidOperationException("ConnectionStrings:Warehouse is required.");
builder.Services.AddSingleton(CreateDataSource);
builder.Services.AddSingleton(CreateUnitOfWorkFactory);
builder.Services.AddSingleton(CreateProductReader);
builder.Services.AddSingleton<PostgresSupplierMovementReader>();
builder.Services.AddSingleton<PostgresAllocationReader>();
builder.Services.AddSingleton<ProductService>();
builder.Services.AddSingleton<SupplierService>();
builder.Services.AddSingleton<SupplierMovementService>();
builder.Services.AddSingleton<AllocationService>();
builder.Services.AddSingleton<InventoryService>();
builder.Services.AddHealthChecks().AddCheck<WarehouseDatabaseHealthCheck>("warehouse-db");
var tokens = new AccessTokens(builder.Configuration);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(ConfigureJwt);
builder.Services.AddAuthorization(ConfigureAuthorization);

void ConfigureJwt(JwtBearerOptions options)
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = tokens.Validation;
}

static void ConfigureAuthorization(Microsoft.AspNetCore.Authorization.AuthorizationOptions options)
{
    var policy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser().RequireClaim("account_type", "employee")
        .RequireClaim("permission", "warehouse.manage").Build();
    options.AddPolicy("warehouse.manage", policy);
}
var app = builder.Build();
app.UseAuthentication();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandler = BusinessExceptionHandler.OnExceptionHandler,
    AllowStatusCode404Response = true
});
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapHealthChecks("/healthz");
var warehouse = app.MapGroup("/api/warehouse").RequireAuthorization("warehouse.manage");
InventoryController.MapRoutes(warehouse);
ProductsController.MapRoutes(warehouse);
SuppliersController.MapRoutes(warehouse);
SupplierMovementsController.MapRoutes(warehouse);
AllocationsController.MapReadRoutes(warehouse);
AllocationsController.MapRoutes(app);
CatalogSyncController.MapRoutes(app);
app.Run(app.Configuration["urls"] ?? "http://127.0.0.1:5103");

Npgsql.NpgsqlDataSource CreateDataSource(IServiceProvider services)
{
    return Npgsql.NpgsqlDataSource.Create(connectionString);
}

UnitOfWorkFactory CreateUnitOfWorkFactory(IServiceProvider services)
{
    return new UnitOfWorkFactory(services.GetRequiredService<Npgsql.NpgsqlDataSource>(), initialStock);
}

PostgresProductReader CreateProductReader(IServiceProvider services)
{
    return new PostgresProductReader(services.GetRequiredService<Npgsql.NpgsqlDataSource>(), initialStock);
}

static void ConfigureSwagger(SwaggerGenOptions options)
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "API склада Бегунок", Version = "v1" });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "BG.BegunOk.WareHouse.Api.xml"));
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.OperationFilter<SwaggerAuthorizationFilter>();
}
