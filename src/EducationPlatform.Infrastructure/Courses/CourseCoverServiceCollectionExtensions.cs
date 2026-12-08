using EducationPlatform.Application.Courses.Covers;
using EducationPlatform.Application.Courses.Covers.Interfaces;
using EducationPlatform.Application.Courses.Covers.Jobs;
using EducationPlatform.Infrastructure.Images;
using EducationPlatform.Infrastructure.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Courses;

/// <summary>Registers the 019 course cover services.</summary>
public static class CourseCoverServiceCollectionExtensions
{
    public static IServiceCollection AddCourseCovers(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CourseCoverOptions>()
            .Bind(configuration.GetSection(CourseCoverOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<CourseCoverOptions>, CourseCoverOptionsValidator>();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<CourseCoverOptions>>().Value);

        services.AddScoped<CourseCoverUrls>();
        services.AddSingleton<ICourseCoverImageProcessor, SkiaCourseCoverImageProcessor>();

        // As avatars (014 research R3): ClamAV and storage may be down for a while; the sweep catches the rest.
        services.AddJob<ProcessCourseCoverJob, ProcessCourseCoverJobHandler>(maxAttempts: 10);
        services.AddRecurringJob<RescanPendingCourseCoversJob>(
            RescanPendingCourseCoversJob.RecurringJobId,
            RescanPendingCourseCoversJob.Cron);

        return services;
    }
}
