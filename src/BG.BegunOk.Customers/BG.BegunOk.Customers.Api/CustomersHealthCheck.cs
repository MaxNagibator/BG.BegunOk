using BG.BegunOk.Customers.Dal;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BG.BegunOk.Customers.Api;

public sealed class CustomersHealthCheck(AddressRepository addresses) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken)
    {
        await addresses.CheckSchemaAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
