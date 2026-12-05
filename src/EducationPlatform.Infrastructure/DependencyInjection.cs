using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Jobs.DeleteClassroomRoom;
using EducationPlatform.Infrastructure.HealthChecks;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Jobs;
using EducationPlatform.Infrastructure.LiveClassrooms;
using EducationPlatform.Infrastructure.LiveKit;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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

        // The interceptor hands background jobs to Hangfire after the save or transaction commits.
        services.AddDbContext<EducationPlatformDbContext>((provider, options) =>
            options.UseNpgsql(postgresConnectionString)
                .AddInterceptors(provider.GetRequiredService<PendingJobsInterceptor>()));

        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<ICourseSessionRepository, CourseSessionRepository>();
        services.AddScoped<ILiveClassroomRepository, LiveClassroomRepository>();
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IClassroomMessageRepository, ClassroomMessageRepository>();

        services.AddScoped<ITeacherValidator, IdentityTeacherValidator>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<EducationPlatformDbContext>());
        services.AddScoped<IClassroomConnectionTokenProvider, LiveKitClassroomConnectionTokenProvider>();
        services.AddScoped<ILiveKitRoomService, LiveKitRoomService>();

        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddSingleton<IClassroomPresenceStore, RedisClassroomPresenceStore>();
        services.AddSingleton<IClassroomHandRaiseStore, RedisClassroomHandRaiseStore>();
        services.AddSingleton<IClassroomBlockStore, RedisClassroomBlockStore>();
        services.AddSingleton<IClassroomMediaGrantStore, RedisClassroomMediaGrantStore>();
        services.AddSingleton<IClassroomEvictionChannel, RedisClassroomEvictionChannel>();

        services.AddAuthentication()
            .AddBearerToken(IdentityConstants.BearerScheme, options =>
            {
                options.BearerTokenExpiration = TimeSpan.FromMinutes(15);
                options.RefreshTokenExpiration = TimeSpan.FromDays(7);
            });
        services.AddAuthorizationBuilder();

        services.AddDataProtection();

        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = true;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<EducationPlatformDbContext>()
        .AddApiEndpoints();

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
            options.InstanceName = "EducationPlatform:";
        });

        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: ["ready"])
            .AddCheck<RedisHealthCheck>("redis", tags: ["ready"]);


        services.AddScoped<IdentitySeeder>();

        services.AddBackgroundJobs(configuration);
        services.AddJob<DeleteClassroomRoomJob, DeleteClassroomRoomJobHandler>(maxAttempts: 5);

        return services;
    }
}
