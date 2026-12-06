using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Jobs;
using EducationPlatform.Application.Recordings.Jobs.DeleteRecordingFiles;
using EducationPlatform.Application.Recordings.Jobs.StartSessionRecording;
using EducationPlatform.Application.Recordings.Jobs.StopSessionRecording;
using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Infrastructure.Jobs;
using EducationPlatform.Infrastructure.LiveKit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Recordings;

public static class RecordingServiceCollectionExtensions
{
    /// <summary>
    /// Session recordings (spec 013): settings validated on start, the LiveKit recorder and webhook verifier,
    /// and the recording jobs. Call after <c>AddBackgroundJobs</c> and <c>AddFileStorage</c>.
    /// </summary>
    public static IServiceCollection AddRecordings(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RecordingSettings>()
            .Bind(configuration.GetSection(RecordingSettings.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<RecordingSettings>, RecordingSettingsValidator>();
        services.AddSingleton(provider => new RecordingOptions
        {
            PlaybackLinkLifetime = TimeSpan.FromMinutes(
                provider.GetRequiredService<IOptions<RecordingSettings>>().Value.PlaybackLinkMinutes)
        });

        services.AddScoped<ISessionRecorder, LiveKitSessionRecorder>();
        services.AddSingleton<ILiveKitWebhookVerifier, LiveKitWebhookVerifier>();
        services.AddScoped<EgressResultApplier>();
        services.AddScoped<RecordingReadAccess>();
        services.AddScoped<PlaylistRewriter>();
        services.AddSingleton<IPlaybackTokenSigner, PlaybackTokenSigner>();

        // The start job records its own failures, so retries cover only a failed save.
        services.AddJob<StartSessionRecordingJob, StartSessionRecordingJobHandler>(maxAttempts: 3);
        services.AddJob<StopSessionRecordingJob, StopSessionRecordingJobHandler>(maxAttempts: 5);

        // Storage may be down for a while, as for 012's file deletion.
        services.AddJob<DeleteRecordingFilesJob, DeleteRecordingFilesJobHandler>(maxAttempts: 10);
        services.AddRecurringJob<ReconcileRecordingsJob>(
            ReconcileRecordingsJob.RecurringJobId,
            ReconcileRecordingsJob.Cron);

        return services;
    }
}
