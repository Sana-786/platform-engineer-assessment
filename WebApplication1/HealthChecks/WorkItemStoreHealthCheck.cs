using Microsoft.Extensions.Diagnostics.HealthChecks;
using WebApplication1.Services;

namespace WebApplication1.HealthChecks;

/// <summary>
/// Readiness check that verifies the work item store is accessible.
/// In production, replace with a real DB check such as AddSqlServer()
/// or AddCosmosDb() registered in Program.cs.
/// </summary>
public class WorkItemStoreHealthCheck : IHealthCheck
{
    private readonly IWorkItemStore _store;

    public WorkItemStoreHealthCheck(IWorkItemStore store) => _store = store;

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken  cancellationToken = default)
    {
        return Task.FromResult(
            _store.IsHealthy
                ? HealthCheckResult.Healthy("Work item store is accessible.")
                : HealthCheckResult.Degraded("Work item store is reporting unhealthy."));
    }
}
