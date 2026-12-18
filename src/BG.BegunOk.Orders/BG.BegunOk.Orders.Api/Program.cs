using BG.BegunOk.Orders.Api;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using BG.BegunOk.Orders.Bll.Services;
using BG.BegunOk.Orders.Api.Controllers;
using BG.BegunOk.Orders.Bll;
using BG.BegunOk.Orders.Repo.Repositories;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var tokens = new AccessTokens(builder.Configuration);
builder.Logging.AddJsonConsole();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(ConfigureSwagger);
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<ICatalogRepository, PostgresCatalogRepository>();
builder.Services.AddSingleton<PostgresCatalogOutbox>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddSingleton<PostgresOrderRepository>();
builder.Services.AddSingleton<IOrderRepository>(services => services.GetRequiredService<PostgresOrderRepository>());
builder.Services.AddSingleton<PostgresDeliveryOutbox>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<OrderManagementService>();
builder.Services.AddScoped<IWarehouse>(services => services.GetRequiredService<WarehouseClient>());
var connectionString = builder.Configuration.GetConnectionString("Orders")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Orders.");
var logisticKey = builder.Configuration["Logistic:IngressKey"]
    ?? throw new InvalidOperationException("Set Logistic__IngressKey.");
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddHttpClient("logistic", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Logistic:Url"] ?? "http://127.0.0.1:5104/");
    client.DefaultRequestHeaders.Add("X-Logistic-Key", logisticKey);
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddHostedService<DeliveryOutbox>();
if (builder.Configuration["Warehouse:CatalogIngressKey"] is { Length: > 0 } catalogKey)
{
    builder.Services.AddHttpClient("warehouse-catalog", ConfigureCatalogClient);
    builder.Services.AddHostedService<CatalogOutboxWorker>();

    void ConfigureCatalogClient(HttpClient client)
    {
        client.BaseAddress = new Uri(builder.Configuration["Warehouse:Url"] ?? "http://127.0.0.1:5103/");
        client.DefaultRequestHeaders.Add("X-Catalog-Key", catalogKey);
        client.Timeout = TimeSpan.FromSeconds(5);
    }
}
builder.Services.AddHttpClient<WarehouseClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Warehouse:Url"] ?? "http://127.0.0.1:5103/");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddHealthChecks().AddCheck<WarehouseClient>("warehouse").AddCheck<OrdersHealthCheck>("orders");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = tokens.Validation;
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("customer", policy => policy.RequireAuthenticatedUser()
        .RequireClaim("account_type", "customer")
        .RequireAssertion(context => Guid.TryParse(context.User.FindFirstValue("sub"), out _)));
    options.AddPolicy("orders.manage", policy => policy.RequireAuthenticatedUser()
        .RequireClaim("account_type", "employee").RequireClaim("permission", "orders.manage"));
    options.AddPolicy("orders.catalog.manage", policy => policy.RequireAuthenticatedUser()
        .RequireClaim("account_type", "employee").RequireClaim("permission", "orders.catalog.manage"));
});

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
app.MapCatalogController();
app.MapStaffCatalogController();
app.MapCustomerOrdersController();
app.MapStaffOrdersController();
app.Run(app.Configuration["urls"] ?? "http://127.0.0.1:5102");

static void ConfigureSwagger(SwaggerGenOptions options)
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "API заказов Бегунок", Version = "v1" });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "BG.BegunOk.Orders.Api.xml"));
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.OperationFilter<SwaggerAuthorizationFilter>();
}

public partial class Program;
