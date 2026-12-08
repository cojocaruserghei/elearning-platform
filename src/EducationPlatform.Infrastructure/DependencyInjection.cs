using EducationPlatform.Infrastructure.Courses;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Catalog.Interfaces;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Courses.Services;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Jobs.DeleteClassroomRoom;
using EducationPlatform.Application.LiveClassrooms.Services;
using EducationPlatform.Infrastructure.Profiles;
using EducationPlatform.Infrastructure.Recordings;
using EducationPlatform.Infrastructure.HealthChecks;
using EducationPlatform.Infrastructure.Email;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Jobs;
using EducationPlatform.Infrastructure.LiveClassrooms;
using EducationPlatform.Infrastructure.LiveKit;
using EducationPlatform.Infrastructure.Notifications;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.Infrastructure.Scanning;
using EducationPlatform.Infrastructure.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace EducationPlatform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var postgresConnectionString =
            configuration.GetConnectionString("education-platform-db")
            ?? throw new InvalidOperationException(
                "PostgreSQL connection string is missing.");

        var redisConnectionString =
            configuration.GetConnectionString("redis")
            ?? throw new InvalidOperationException(
                "Redis connection string is missing.");

        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(redisConnectionString));

        services.AddSingleton<
            IValidateOptions<LiveKitOptions>,
            LiveKitOptionsValidator>();

        services.AddOptions<LiveKitOptions>()
            .Bind(configuration.GetSection(LiveKitOptions.SectionName))
            .ValidateOnStart();

        // The interceptors act after the save or transaction commits: one hands background jobs to
        // Hangfire, the other pushes new and combined notifications to their recipients (022).
        services.AddScoped<NotificationPushInterceptor>();
        services.AddDbContext<EducationPlatformDbContext>((provider, options) =>
            options.UseNpgsql(postgresConnectionString)
                .AddInterceptors(
                    provider.GetRequiredService<PendingJobsInterceptor>(),
                    provider.GetRequiredService<NotificationPushInterceptor>()));

        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<ICourseSessionRepository, CourseSessionRepository>();
        services.AddScoped<ILiveClassroomRepository, LiveClassroomRepository>();
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<ICatalogReadRepository, CatalogReadRepository>();
        services.AddScoped<IClassroomMessageRepository, ClassroomMessageRepository>();
        services.AddScoped<ICourseInvitationRepository, CourseInvitationRepository>();
        services.AddScoped<ICourseMaterialRepository, CourseMaterialRepository>();
        services.AddScoped<ICourseFaqRepository, CourseFaqRepository>();
        services.AddScoped<ISessionRecordingRepository, SessionRecordingRepository>();
        services.AddScoped<CourseContentAccess>();

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<EducationPlatformDbContext>());
        services.AddScoped<IClassroomConnectionTokenProvider, LiveKitClassroomConnectionTokenProvider>();
        services.AddScoped<ILiveKitRoomService, LiveKitRoomService>();
        services.AddScoped<ICourseClassroomEvictor, CourseClassroomEvictor>();

        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddSingleton<IClassroomPresenceStore, RedisClassroomPresenceStore>();
        services.AddSingleton<IClassroomHandRaiseStore, RedisClassroomHandRaiseStore>();
        services.AddSingleton<IClassroomBlockStore, RedisClassroomBlockStore>();
        services.AddSingleton<IClassroomMediaGrantStore, RedisClassroomMediaGrantStore>();
        services.AddSingleton<IClassroomEvictionChannel, RedisClassroomEvictionChannel>();

        services.AddPlatformIdentity();

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
            options.InstanceName = "EducationPlatform:";
        });

        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: ["ready"])
            .AddCheck<RedisHealthCheck>("redis", tags: ["ready"])
            .AddCheck<StorageHealthCheck>("file-storage", tags: ["ready"])
            .AddCheck<ClamAvHealthCheck>("clamav", tags: ["ready"]);

        // 012: course materials storage and scanning.
        services.AddFileStorage(configuration);
        services.AddOptions<ClamAvOptions>()
            .Bind(configuration.GetSection(ClamAvOptions.SectionName));
        services.AddSingleton<ClamAvScanner>();
        services.AddSingleton<IMalwareScanner>(provider => provider.GetRequiredService<ClamAvScanner>());

        services.AddBackgroundJobs(configuration);
        services.AddJob<DeleteClassroomRoomJob, DeleteClassroomRoomJobHandler>(maxAttempts: 5);

        // 012 research R6: the scanner and storage may be down for a while, so ten attempts.
        services.AddJob<ScanCourseMaterialJob, ScanCourseMaterialJobHandler>(maxAttempts: 10);
        services.AddJob<DeleteStoredFileJob, DeleteStoredFileJobHandler>(maxAttempts: 10);
        services.AddJob<DeleteStoredFolderJob, DeleteStoredFolderJobHandler>(maxAttempts: 10);
        services.AddRecurringJob<RescanPendingMaterialsJob>(
            RescanPendingMaterialsJob.RecurringJobId,
            RescanPendingMaterialsJob.Cron);
        services.AddEmailDelivery(configuration);
        services.AddNotifications(configuration);

        // 013: session recordings.
        services.AddRecordings(configuration);

        // 014: user profiles and avatars.
        services.AddProfiles(configuration);
        services.AddCourseCovers(configuration);

        return services;
    }

    /// <summary>
    /// ASP.NET Identity, the bearer token scheme and the identity services (005). Also used by the
    /// integration tests, with their own <see cref="EducationPlatformDbContext"/>.
    /// </summary>
    public static IServiceCollection AddPlatformIdentity(this IServiceCollection services)
    {
        services.AddAuthentication()
            .AddBearerToken(IdentityConstants.BearerScheme, options =>
            {
                // 005 FR-004. The bearer scheme only validates access tokens; AuthTokenService issues
                // both tokens and keeps the refresh tokens in the database.
                options.BearerTokenExpiration = TimeSpan.FromMinutes(15);
                options.RefreshTokenExpiration = TimeSpan.FromDays(7);
            });
        services.AddAuthorizationBuilder();

        services.AddDataProtection();

        // No AddApiEndpoints(): the Identity API endpoints are not mapped (005 Gap 13). The sign-in
        // manager is still needed for the password check with lockout.
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = true;
            // 005 FR-002 has no symbol rule; Identity requires one unless told otherwise.
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<EducationPlatformDbContext>()
        .AddSignInManager();

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IAuthTokenService, AuthTokenService>();
        services.AddScoped<ITeacherValidator, IdentityTeacherValidator>();
        services.AddScoped<DatabaseMigrator>();
        services.AddScoped<IdentitySeeder>();

        return services;
    }
}
