using EducationPlatform.Infrastructure.Scanning;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EducationPlatform.Infrastructure.HealthChecks;

/// <summary>The virus scanner (spec 012). Degraded, not Unhealthy: uploads wait as Pending until it is back.</summary>
public sealed class ClamAvHealthCheck(ClamAvScanner scanner) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await scanner.PingAsync(cancellationToken)
                ? HealthCheckResult.Healthy("ClamAV is available.")
                : HealthCheckResult.Degraded("ClamAV gave an unexpected answer.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return HealthCheckResult.Degraded("ClamAV is unavailable.", exception);
        }
    }
}
