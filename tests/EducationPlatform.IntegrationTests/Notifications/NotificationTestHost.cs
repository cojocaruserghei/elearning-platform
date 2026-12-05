using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Infrastructure.Notifications;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.IntegrationTests.Email;
using EducationPlatform.IntegrationTests.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Notifications;

/// <summary>
/// The production job, email and notification registrations on a test database, in Development, with
/// the course, session and enrollment repositories the notification use cases need.
/// </summary>
public static class NotificationTestHost
{
    // A test-only signing key (32 bytes of 0x07).
    public const string TestKey = "BwcHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwc=";

    public static JobsTestHost Create(
        string connectionString,
        Action<IServiceCollection>? configure = null,
        IReadOnlyDictionary<string, string?>? settings = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["Notifications:ApiPublicBaseUrl"] = "http://localhost:5253",
            ["Notifications:Unsubscribe:Keys:0:Id"] = "1",
            ["Notifications:Unsubscribe:Keys:0:Secret"] = TestKey,
        };

        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            values[key] = value;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        return EmailTestHost.Create(
            connectionString,
            services =>
            {
                services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<EducationPlatformDbContext>());
                services.AddScoped<ICourseRepository, CourseRepository>();
                services.AddScoped<ICourseSessionRepository, CourseSessionRepository>();
                services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
                services.AddNotifications(configuration);
                configure?.Invoke(services);
            },
            settings);
    }
}
