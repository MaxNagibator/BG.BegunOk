using BG.BegunOk.Orders.Arm.Components;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddHttpClient("auth", ConfigureAuth);
builder.Services.AddHttpClient("orders", ConfigureOrders);
builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseAntiforgery();
app.MapHealthChecks("/healthz");
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run(app.Configuration["urls"] ?? "http://127.0.0.1:5176");

void ConfigureAuth(HttpClient client)
{
    client.BaseAddress = new Uri(builder.Configuration["Auth:Url"] ?? "http://127.0.0.1:5101/");
    client.Timeout = TimeSpan.FromSeconds(10);
}

void ConfigureOrders(HttpClient client)
{
    client.BaseAddress = new Uri(builder.Configuration["Orders:Url"] ?? "http://127.0.0.1:5102/");
    client.Timeout = TimeSpan.FromSeconds(10);
}
