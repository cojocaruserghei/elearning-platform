using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Jobs;
using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Images;
using EducationPlatform.Infrastructure.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Profiles;

/// <summary>Registers the 014 user profile services.</summary>
public static class ProfileServiceCollectionExtensions
{
    public static IServiceCollection AddProfiles(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ProfileOptions>()
            .Bind(configuration.GetSection(ProfileOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<ProfileOptions>, ProfileOptionsValidator>();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<ProfileOptions>>().Value);

        services.AddScoped<IUserProfileStore, UserProfileStore>();
        services.AddScoped<AvatarUrls>();
        services.AddSingleton<IAvatarImageProcessor, SkiaAvatarImageProcessor>();

        // Research R3: ClamAV and storage may be down for a while, so ten attempts; the sweep catches the rest.
        services.AddJob<ProcessAvatarUploadJob, ProcessAvatarUploadJobHandler>(maxAttempts: 10);
        services.AddRecurringJob<RescanPendingAvatarsJob>(
            RescanPendingAvatarsJob.RecurringJobId,
            RescanPendingAvatarsJob.Cron);

        return services;
    }
}
