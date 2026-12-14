using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

internal sealed class WarehouseDatabaseHealthCheck(NpgsqlDataSource dataSource) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            SELECT initialized FROM public.inventory WHERE id = 1
            UNION ALL SELECT false FROM public.products WHERE false
            UNION ALL SELECT false FROM public.suppliers WHERE false
            UNION ALL SELECT false FROM public.allocations WHERE false
            UNION ALL SELECT false FROM public.allocation_items WHERE false
            UNION ALL SELECT false FROM public.supplier_movements WHERE false
            """);
        command.CommandTimeout = 3;
        return await command.ExecuteScalarAsync(cancellationToken) is bool
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy();
    }
}
