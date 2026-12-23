using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;


namespace BG.BegunOk.Logistic.Api.IntegrationTests;

public sealed class ApiFactory(string connectionString, string signingKey) : WebApplicationFactory<Program>
{
    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(ConfigureSettings);
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(ConfigureDirectory);
    }

    private static void ConfigureDirectory(IServiceCollection services)
    {
        services.AddTransient<CourierDirectoryHandler>();
        services.AddSingleton<GeoTestHandler>();
        services.AddHttpClient<GeoClient>().ConfigurePrimaryHttpMessageHandler<GeoTestHandler>();
        services.AddHttpClient("auth").ConfigurePrimaryHttpMessageHandler<CourierDirectoryHandler>();
    }

    private void ConfigureSettings(IConfigurationBuilder configuration)
    {
        configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Logistic"] = connectionString, ["Auth:SigningKey"] = signingKey, ["Staff:AuthKey"] = ApiFixture.InternalKey, ["Logistic:IngressKey"] = ApiFixture.InternalKey, ["Logistic:DirectoryKey"] = ApiFixture.InternalKey, ["Geo:InternalKey"] = ApiFixture.InternalKey, ["Logistic:Url"] = "http://127.0.0.1:1/" });
    }
}
