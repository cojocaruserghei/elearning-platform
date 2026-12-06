using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Infrastructure.Storage;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EducationPlatform.Infrastructure.HealthChecks;

/// <summary>File storage for course materials (spec 012). Degraded, not Unhealthy: the rest of the API works.</summary>
public sealed class StorageHealthCheck(IFileStorage storage) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            switch (storage)
            {
                case S3FileStorage s3:
                    await s3.PingAsync(cancellationToken);
                    break;
                case AzureBlobFileStorage azure:
                    await azure.PingAsync(cancellationToken);
                    break;
            }

            return HealthCheckResult.Healthy("File storage is available.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return HealthCheckResult.Degraded("File storage is unavailable.", exception);
        }
    }
}
