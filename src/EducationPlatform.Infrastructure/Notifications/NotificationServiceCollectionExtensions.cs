using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Jobs.SendMaterialAddedEmail;
using EducationPlatform.Application.Notifications.Jobs.SendQuestionAnsweredEmail;
using EducationPlatform.Application.Notifications.Jobs.SendStudentEnrolledEmail;
using EducationPlatform.Application.Notifications.Jobs.SendStudentQuestionEmail;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Infrastructure.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Notifications;

public static class NotificationServiceCollectionExtensions
{
    /// <summary>
    /// Notifications (spec 011): settings, repositories, the recipient lookup, unsubscribe links, the
    /// publisher, the notifiers and the recurring jobs. Call after <c>AddEmailDelivery</c>. Fails on start
    /// when the <c>Notifications</c> settings are invalid.
    /// </summary>
    public static IServiceCollection AddNotifications(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<NotificationSettings>()
            .Bind(configuration.GetSection(NotificationSettings.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<NotificationSettings>, NotificationSettingsValidator>();

        services.AddSingleton<UnsubscribeTokenSigner>();
        services.AddScoped<IUnsubscribeLinks, SignedUnsubscribeLinks>();

        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationPreferencesRepository, NotificationPreferencesRepository>();
        services.AddScoped<IRecipientDirectory, RecipientDirectory>();
        services.AddScoped<INotificationPublisher, NotificationPublisher>();
        services.AddScoped<IDailyDigestQuery, DailyDigestQuery>();
        services.AddScoped<ISessionChangeNotifier, SessionChangeNotifier>();
        services.AddScoped<ICourseContentNotifier, CourseContentNotifier>();
        services.AddJob<SendMaterialAddedEmailJob, SendMaterialAddedEmailJobHandler>(maxAttempts: 3);
        services.AddScoped<IEnrollmentNotifier, EnrollmentNotifier>();
        services.AddScoped<ICourseTeacherNotifier, CourseTeacherNotifier>();
        services.AddJob<SendStudentEnrolledEmailJob, SendStudentEnrolledEmailJobHandler>(maxAttempts: 3);
        services.AddScoped<IQuestionNotifier, QuestionNotifier>();
        services.AddJob<SendStudentQuestionEmailJob, SendStudentQuestionEmailJobHandler>(maxAttempts: 3);
        services.AddJob<SendQuestionAnsweredEmailJob, SendQuestionAnsweredEmailJobHandler>(maxAttempts: 3);

        services.AddRecurringJob<DailyDigestJob>(DailyDigestJob.RecurringJobId, DailyDigestJob.Cron);
        services.AddRecurringJob<CleanupNotifications>(CleanupNotifications.RecurringJobId, CleanupNotifications.Cron);

        return services;
    }
}
