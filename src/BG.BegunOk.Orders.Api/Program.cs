using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;

var builder = WebApplication.CreateBuilder(args);
var tokens = new AccessTokens(builder.Configuration);
builder.Services.AddSingleton<Catalog>();
builder.Services.AddSingleton<Orders>();
builder.Services.AddHealthChecks();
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
});

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/healthz");
app.MapCatalogEndpoints();
app.MapCustomerOrderEndpoints();
app.MapStaffOrderEndpoints();
app.Run(app.Configuration["urls"] ?? "http://127.0.0.1:5102");
