using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Materials;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Storage;

public static class StorageServiceCollectionExtensions
{
    /// <summary>
    /// <see cref="IFileStorage"/> for <c>Storage:Provider</c>, the quota as <see cref="MaterialOptions"/>,
    /// and the Development bucket creation (spec 012 research R2).
    /// </summary>
    public static IServiceCollection AddFileStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<StorageOptions>, StorageOptionsValidator>();
        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<IFileStorage>(provider =>
        {
            var options = provider.GetRequiredService<IOptions<StorageOptions>>();
            var time = provider.GetRequiredService<TimeProvider>();

            return options.Value.Provider == StorageOptions.AzureBlobProvider
                ? new AzureBlobFileStorage(options, time)
                : new S3FileStorage(options, time);
        });

        services.AddSingleton(provider => new MaterialOptions
        {
            QuotaBytes = provider.GetRequiredService<IOptions<StorageOptions>>().Value.CourseQuotaBytes
        });

        services.AddHostedService<StorageBucketInitializer>();

        return services;
    }
}
