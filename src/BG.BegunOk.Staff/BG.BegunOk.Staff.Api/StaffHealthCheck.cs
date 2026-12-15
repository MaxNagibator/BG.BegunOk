using BG.BegunOk.Staff.Bll;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BG.BegunOk.Staff.Api;

internal sealed class StaffHealthCheck(IEmployeeRepository repository) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct)
    {
        await repository.CheckReadinessAsync(ct);
        return HealthCheckResult.Healthy();
    }
}
