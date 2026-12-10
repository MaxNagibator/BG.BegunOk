using Microsoft.Extensions.Diagnostics.HealthChecks;
using BG.BegunOk.Auth.Repo;

namespace BG.BegunOk.Auth.Api;

internal sealed class AuthDatabaseHealthCheck(PostgresAccountRepository accounts) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await accounts.CheckReadinessAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
