using BG.BegunOk.Orders.Repo.Repositories;
using Microsoft.Extensions.Diagnostics.HealthChecks;

internal sealed class OrdersHealthCheck(PostgresOrderRepository repository) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken)
    {
        await repository.CheckHealthAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
