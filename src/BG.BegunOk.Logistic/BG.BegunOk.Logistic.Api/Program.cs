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
builder.Services.AddSingleton<Deliveries>();
builder.Services.AddHealthChecks().AddCheck<Deliveries>("deliveries");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = tokens.Validation;
});
builder.Services.AddAuthorization(options => options.AddPolicy("orders.manage", policy =>
    policy.RequireAuthenticatedUser().RequireClaim("account_type", "employee")
        .RequireClaim("permission", "orders.manage")));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/healthz");
app.MapPut("/internal/deliveries/{customerId:guid}/{orderId:guid}", async (
    Guid customerId, Guid orderId, DeliveryRequest request, HttpContext context,
    Deliveries deliveries, CancellationToken cancellationToken) =>
{
    var suppliedKey = context.Request.Headers["X-Logistic-Key"].ToString();
    if (string.IsNullOrWhiteSpace(suppliedKey) ||
        !CryptographicOperations.FixedTimeEquals(expectedKey, SHA256.HashData(Encoding.UTF8.GetBytes(suppliedKey))))
        return Results.Unauthorized();

    if (customerId == Guid.Empty || orderId == Guid.Empty || request.Address?.Trim() is not { Length: >= 5 and <= 240 } ||
        request.CreatedAt == default || request.Items is not { Length: > 0 } ||
        request.Items.Any(item => item is null || string.IsNullOrWhiteSpace(item.ProductId) ||
            string.IsNullOrWhiteSpace(item.Name) || item.Quantity is < 1 or > 20))
        return Results.BadRequest();

    await deliveries.AcceptAsync(customerId, orderId, request, cancellationToken);
    return Results.NoContent();
});

var staff = app.MapGroup("/api/staff/deliveries").RequireAuthorization("orders.manage");
staff.MapGet("", (Deliveries deliveries, CancellationToken cancellationToken) =>
    deliveries.ListAsync(null, null, cancellationToken));
staff.MapGet("/{customerId:guid}/{orderId:guid}", async (
    Guid customerId, Guid orderId, Deliveries deliveries, CancellationToken cancellationToken) =>
{
    var matches = await deliveries.ListAsync(customerId, orderId, cancellationToken);
    return matches.Count == 0 ? Results.NotFound() : Results.Ok(matches[0]);
});

app.Run(app.Configuration["urls"] ?? "http://127.0.0.1:5104");
