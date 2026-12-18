using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace BG.BegunOk.Orders.Api.IntegrationTests;

public sealed class ApiFactory(string connectionString, string signingKey) : WebApplicationFactory<Program>
{
    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(ConfigureSettings);
        return base.CreateHost(builder);
    }

    private void ConfigureSettings(IConfigurationBuilder configuration)
    {
        configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Orders"] = connectionString,
            ["Auth:SigningKey"] = signingKey,
            ["Logistic:IngressKey"] = ApiFixture.InternalKey,
            ["Logistic:Url"] = "http://logistic.test/",
            ["Warehouse:Url"] = "http://warehouse.test/",
            ["Swagger:Enabled"] = "true"
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(ConfigureDependencies);
    }

    private static void ConfigureDependencies(IServiceCollection services)
    {
        services.AddTransient<TestDependenciesHandler>();
        services.ConfigureHttpClientDefaults(ConfigureHttpClient);
    }

    private static void ConfigureHttpClient(IHttpClientBuilder builder)
    {
        builder.ConfigurePrimaryHttpMessageHandler<TestDependenciesHandler>();
    }
}
