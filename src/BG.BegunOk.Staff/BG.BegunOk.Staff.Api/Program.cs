using BG.BegunOk.Staff.Bll.Services;
using BG.BegunOk.Staff.Api.Controllers;
using BG.BegunOk.Staff.Api;
using BG.BegunOk.Staff.Bll;
using BG.BegunOk.Staff.Dal;
using Microsoft.AspNetCore.Authentication.JwtBearer;

var builder = WebApplication.CreateBuilder(args);
var tokens = new AccessTokens(builder.Configuration);
builder.Services.AddStaffData(builder.Configuration);
builder.Services.AddScoped<EmployeeService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = tokens.Validation;
});
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks().AddCheck<StaffHealthCheck>("postgresql", timeout: TimeSpan.FromSeconds(3));

var app = builder.Build();
app.MapHealthChecks("/healthz");
app.MapEmployeesController();
app.Run(app.Configuration["urls"] ?? "http://127.0.0.1:5106");

public partial class Program;
