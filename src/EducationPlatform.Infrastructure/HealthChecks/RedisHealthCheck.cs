using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EducationPlatform.Infrastructure.HealthChecks;

public sealed class RedisHealthCheck(
    IServiceScopeFactory scopeFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();

            var cache = scope.ServiceProvider
                .GetRequiredService<IDistributedCache>();

            await cache.GetAsync(
                "__health_check__",
                cancellationToken);

            return HealthCheckResult.Healthy("Redis is available.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                "Redis is unavailable.",
                exception);
        }
    }
}
