using System.Net.Mail;
using System.Text.Json;
using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Infrastructure.Persistence;

namespace EducationPlatform.Infrastructure.Email;

/// <summary>
/// Adds the email to the scoped <see cref="EducationPlatformDbContext"/>, so it is stored by the
/// caller's own save (spec 009 research R2), and asks for an immediate send. The job is handed to
/// Hangfire only after that save commits; the <c>email.sweep</c> job covers a lost hand-over.
/// </summary>
public sealed class EfEmailOutbox(
    EducationPlatformDbContext context,
    IJobScheduler jobScheduler,
    TimeProvider timeProvider) : IEmailOutbox
{
    public static readonly JsonSerializerOptions ModelJsonOptions = new(JsonSerializerDefaults.Web);

    private bool sendQueued;

    public Guid Enqueue<TMessage>(TMessage message, EmailRecipient to, EmailOptions? options = null)
        where TMessage : IEmailMessage
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(to);

        var address = to.Address?.Trim();
        if (string.IsNullOrEmpty(address) ||
            address.Length > OutgoingEmail.ToAddressMaxLength ||
            !MailAddress.TryCreate(address, out var parsed) ||
            parsed.Address != address)
        {
            throw new ArgumentException("The recipient's email address is blank or malformed.", nameof(to));
        }

        var unsubscribeUrl = options?.UnsubscribeUrl;
        if (unsubscribeUrl is { IsAbsoluteUri: false })
        {
            throw new ArgumentException("The unsubscribe URL must be absolute.", nameof(options));
        }

        var unsubscribePageUrl = options?.UnsubscribePageUrl;
        if (unsubscribePageUrl is not null && (unsubscribeUrl is null || !unsubscribePageUrl.IsAbsoluteUri))
        {
            throw new ArgumentException(
                "The unsubscribe page URL must be absolute and needs an unsubscribe URL.",
                nameof(options));
        }

        var displayName = to.DisplayName is null ? null : EmailTemplateRenderer.OneLine(to.DisplayName);
        if (displayName is { Length: > OutgoingEmail.ToNameMaxLength })
        {
            displayName = displayName[..OutgoingEmail.ToNameMaxLength];
        }

        var email = OutgoingEmail.Create(
            TMessage.TemplateName,
            address,
            displayName,
            EmailLanguages.Normalize(options?.Language),
            JsonSerializer.Serialize(message, ModelJsonOptions),
            unsubscribeUrl?.AbsoluteUri,
            timeProvider.GetUtcNow(),
            unsubscribePageUrl?.AbsoluteUri);

        context.OutgoingEmails.Add(email);

        if (!sendQueued)
        {
            jobScheduler.Enqueue(new SendDueEmailsJob());
            sendQueued = true;
        }

        return email.Id;
    }
}
