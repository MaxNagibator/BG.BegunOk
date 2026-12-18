using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using BG.BegunOk.Staff.Bll;

namespace BG.BegunOk.Staff.Api.IntegrationTests;

public sealed class ApiFactory(string connectionString, string signingKey) : WebApplicationFactory<Program>
{
    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(ConfigureSettings);
        return base.CreateHost(builder);
    }

    private void ConfigureSettings(IConfigurationBuilder configuration)
    {
        configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Staff"] = connectionString, ["Auth:SigningKey"] = signingKey, ["Staff:AuthKey"] = ApiFixture.InternalKey, ["Logistic:IngressKey"] = ApiFixture.InternalKey, ["Logistic:Url"] = "http://127.0.0.1:1/" });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(ConfigureDependencies);
    }

    private static void ConfigureDependencies(IServiceCollection services)
    {
        services.AddSingleton<IEmployeeAccounts, TestEmployeeAccounts>();
    }
}
