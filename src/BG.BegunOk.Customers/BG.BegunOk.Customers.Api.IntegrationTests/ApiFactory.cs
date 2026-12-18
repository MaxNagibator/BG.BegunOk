using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;


namespace BG.BegunOk.Customers.Api.IntegrationTests;

public sealed class ApiFactory(string connectionString, string signingKey) : WebApplicationFactory<Program>
{
    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(ConfigureSettings);
        return base.CreateHost(builder);
    }

    private void ConfigureSettings(IConfigurationBuilder configuration)
    {
        configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Customers"] = connectionString, ["Auth:SigningKey"] = signingKey, ["Staff:AuthKey"] = ApiFixture.InternalKey, ["Logistic:IngressKey"] = ApiFixture.InternalKey, ["Logistic:Url"] = "http://127.0.0.1:1/" });
    }
}
