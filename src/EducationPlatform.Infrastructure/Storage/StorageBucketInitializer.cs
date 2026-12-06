using EducationPlatform.Application.Common.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Storage;

/// <summary>
/// Creates the bucket or container at startup when <c>Storage:CreateBucketOnStartup</c> is on
/// (Development), and applies <c>Storage:CorsOrigins</c> to it (spec 013). A failure is logged and doesn't
/// stop the API: uploads fail until storage is reachable.
/// </summary>
public sealed partial class StorageBucketInitializer(
    IFileStorage storage,
    IOptions<StorageOptions> options,
    ILogger<StorageBucketInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.CreateBucketOnStartup)
        {
            return;
        }

        try
        {
            switch (storage)
            {
                case S3FileStorage s3:
                    await s3.EnsureBucketAsync(cancellationToken);
                    if (options.Value.CorsOrigins.Count > 0)
                    {
                        await s3.ApplyCorsAsync(options.Value.CorsOrigins, cancellationToken);
                    }

                    break;
                case AzureBlobFileStorage azure:
                    await azure.EnsureContainerAsync(cancellationToken);
                    if (options.Value.CorsOrigins.Count > 0)
                    {
                        await azure.ApplyCorsAsync(options.Value.CorsOrigins, cancellationToken);
                    }

                    break;
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogCreateFailed(exception);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not create the storage bucket at startup.")]
    private partial void LogCreateFailed(Exception exception);
}
