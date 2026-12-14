using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

internal sealed class WarehouseDatabaseHealthCheck(NpgsqlDataSource dataSource) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("SELECT 1 FROM public.inventory WHERE id = 1");
        command.CommandTimeout = 3;
        return await command.ExecuteScalarAsync(cancellationToken) is int
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy();
    }
}
