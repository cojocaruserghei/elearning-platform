using EducationPlatform.Application.Common.Email;
using EducationPlatform.Infrastructure.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Email;

public static class EmailServiceCollectionExtensions
{
    /// <summary>
    /// The email outbox, sender and jobs (spec 009). Call after <c>AddBackgroundJobs</c>. Fails at once
    /// when a template file is missing, and on start when the <c>Email</c> settings are invalid.
    /// </summary>
    public static IServiceCollection AddEmailDelivery(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<EmailSettings>()
            .Bind(configuration.GetSection(EmailSettings.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<EmailSettings>, EmailSettingsValidator>();

        var catalog = new EmailTemplateCatalog();
        var missing = catalog.FindMissing();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"Email templates are missing: {string.Join(", ", missing)}.");
        }

        services.AddSingleton(catalog);
        services.AddSingleton<IEmailTemplateRenderer, EmailTemplateRenderer>();

        services.AddScoped<IEmailOutbox, EfEmailOutbox>();
        services.AddScoped<IOutgoingEmailStore, OutgoingEmailStore>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<EmailProcessor>();

        services.AddJob<SendDueEmailsJob, SendDueEmailsJobHandler>(maxAttempts: 1);
        services.AddRecurringJob<SweepDueEmails>(SweepDueEmails.RecurringJobId, SweepDueEmails.Cron);
        services.AddRecurringJob<CleanupOutgoingEmails>(CleanupOutgoingEmails.RecurringJobId, CleanupOutgoingEmails.Cron);

        return services;
    }
}
