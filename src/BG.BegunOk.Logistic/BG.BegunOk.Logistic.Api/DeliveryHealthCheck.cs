using BG.BegunOk.Logistic.Repo.Repositories;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BG.BegunOk.Logistic.Api;

public sealed class DeliveryHealthCheck(PostgresDeliveryRepository repository) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        await repository.CheckSchemaAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
