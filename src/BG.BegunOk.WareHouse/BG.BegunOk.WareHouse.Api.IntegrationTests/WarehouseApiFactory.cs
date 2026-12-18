using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests;

public sealed class WarehouseApiFactory(string connectionString, string signingKey, RequestLogProvider logs)
    : WebApplicationFactory<RequestLoggingMiddleware>
{
    public const string CatalogKey = "warehouse-integration-catalog-key";

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(ConfigureTestSettings);
        builder.ConfigureLogging(ConfigureTestLogging);
        return base.CreateHost(builder);
    }

    private void ConfigureTestLogging(ILoggingBuilder logging)
    {
        logging.AddProvider(logs);
    }

    private void ConfigureTestSettings(IConfigurationBuilder configuration)
    {
        configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Warehouse"] = connectionString,
            ["Auth:SigningKey"] = signingKey,
            ["Warehouse:CatalogIngressKey"] = CatalogKey,
            ["Swagger:Enabled"] = "true"
        });
    }
}
