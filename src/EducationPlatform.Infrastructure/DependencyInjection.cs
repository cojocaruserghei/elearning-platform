using EducationPlatform.Infrastructure.Courses;
using EducationPlatform.Application.AdminDashboard.Interfaces;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Catalog.Interfaces;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Courses.Questions.Services;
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
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Http;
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
        services.AddScoped<IAdminDashboardReadRepository, AdminDashboardReadRepository>();
        services.AddScoped<IClassroomMessageRepository, ClassroomMessageRepository>();
        services.AddScoped<ICourseInvitationRepository, CourseInvitationRepository>();
        services.AddScoped<ICourseMaterialRepository, CourseMaterialRepository>();
        services.AddScoped<ICourseFaqRepository, CourseFaqRepository>();
        services.AddScoped<ICourseTeacherChangeRepository, CourseTeacherChangeRepository>();
        services.AddScoped<ICourseQuestionRepository, CourseQuestionRepository>();
        services.AddScoped<ISessionRecordingRepository, SessionRecordingRepository>();
        services.AddScoped<CourseContentAccess>();
        services.AddScoped<CourseQuestionAccess>();
        services.AddScoped<QuestionSourceResolver>();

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
        // 023 research R2: named, because ASP.NET Core picks the only scheme as the default only while
        // there is just one, and Google sign-in adds two more.
        services.AddAuthentication(IdentityConstants.BearerScheme)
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

    /// <summary>
    /// Google sign-in (023 research R1, R2, R8, R9). Always registers <see cref="IExternalSignInProviders"/>;
    /// the external cookie and the Google scheme only when the client id and secret are configured.
    /// <paramref name="configureGoogle"/> lets the API add its redirects for failures (research R7).
    /// </summary>
    public static IServiceCollection AddGoogleSignIn(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<GoogleOptions>? configureGoogle = null)
    {
        var googleOptions = configuration.GetSection(GoogleSignInOptions.SectionName).Get<GoogleSignInOptions>()
                            ?? new GoogleSignInOptions();

        services.AddSingleton(googleOptions);
        services.AddSingleton<IExternalSignInProviders, ExternalSignInProviders>();

        if (!googleOptions.IsConfigured)
        {
            return services;
        }

        services.AddAuthentication()
            .AddCookie(IdentityConstants.ExternalScheme, options =>
            {
                // Holds the Google identity between the callback and the complete step only.
                options.Cookie.Name = "ep_external";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                // Lax: the return from Google is a cross-site navigation (research R2).
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.Path = "/api/identity/google";
                options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
                options.SlidingExpiration = false;
            })
            .AddGoogle(options =>
            {
                options.ClientId = googleOptions.ClientId!;
                options.ClientSecret = googleOptions.ClientSecret!;
                options.SignInScheme = IdentityConstants.ExternalScheme;
                options.CallbackPath = "/api/identity/google/callback";
                // FR-011: Google's tokens are never kept.
                options.SaveTokens = false;
                options.Scope.Clear();
                options.Scope.Add("openid");
                options.Scope.Add("email");
                options.Scope.Add("profile");
                // Research R9: the default claim actions do not map the verified flag.
                options.ClaimActions.MapJsonKey("email_verified", "email_verified");
                configureGoogle?.Invoke(options);
            });

        return services;
    }
}
