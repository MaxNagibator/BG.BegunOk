using BG.BegunOk.Logistic.Geo.Api.Repositories;

using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BG.BegunOk.Logistic.Geo.Api.Health;

/// <summary>
/// Проверяет доступность таблиц отдельной базы Geo.
/// </summary>
public sealed class GeoHealthCheck(GeoRepository repository) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        await repository.CheckAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
