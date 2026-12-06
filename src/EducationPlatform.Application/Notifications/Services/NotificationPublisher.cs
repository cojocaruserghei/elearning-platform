using System.Text.Json;
using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Notifications.Services;

/// <summary>
/// Adds notifications and their optional emails to the caller's unit of work
/// (contracts/notification-publisher.md; research R1, R3, R4, R7). It never saves.
/// </summary>
public sealed class NotificationPublisher(
    INotificationRepository notifications,
    IRecipientDirectory recipientDirectory,
    IEmailOutbox emailOutbox,
    IUnsubscribeLinks unsubscribeLinks,
    IJobScheduler jobScheduler,
    TimeProvider timeProvider,
    ILogger<NotificationPublisher> logger) : INotificationPublisher
{
    /// <summary>How long after the first notification another one is combined into it (FR-008).</summary>
    public static readonly TimeSpan CombineWindow = TimeSpan.FromMinutes(5);

    public async Task PublishAsync(NotificationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Payload);

        if (request.CombineKey is not null && request.Payload is not ICombinablePayload)
        {
            throw new ArgumentException(
                $"A combine key needs a payload that implements {nameof(ICombinablePayload)}.",
                nameof(request));
        }

        if (request.CombineKey is not null && request.DedupKey is not null)
        {
            throw new ArgumentException("A request can't have both a combine key and a dedup key.", nameof(request));
        }

        if (request.AfterCombineWindow is not null && request.CombineKey is null)
        {
            throw new ArgumentException("A follow-up after the combine window needs a combine key.", nameof(request));
        }

        var userIds = request.RecipientIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (userIds.Count == 0)
        {
            return;
        }

        var recipients = await recipientDirectory.GetActiveRecipientsAsync(userIds, cancellationToken);
        if (recipients.Count == 0)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        var payloadJson = NotificationPayloads.Serialize(request.Payload);

        foreach (var recipient in recipients)
        {
            await AddNotificationAsync(request, recipient, payloadJson, now, cancellationToken);

            if (request.Email is not null && recipient.EmailNotificationsEnabled)
            {
                QueueEmail(request.Email(recipient), recipient);
            }
        }
    }

    private async Task AddNotificationAsync(
        NotificationRequest request,
        Recipient recipient,
        string payloadJson,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (request.CombineKey is not null)
        {
            var open = await notifications.FindOpenCombinableAsync(
                recipient.UserId,
                request.Type,
                request.CombineKey,
                now - CombineWindow,
                cancellationToken);

            if (open is not null)
            {
                using var existing = JsonDocument.Parse(open.PayloadJson);
                var combined = ((ICombinablePayload)request.Payload).CombineWith(existing.RootElement);
                open.ReplacePayload(NotificationPayloads.Serialize(combined));
                return;
            }
        }

        var notification = Notification.Create(
            recipient.UserId,
            request.Type,
            payloadJson,
            now,
            request.CombineKey,
            request.DedupKey?.Invoke(recipient));

        await notifications.AddAsync(notification, cancellationToken);
        request.AfterCombineWindow?.ScheduleOn(jobScheduler, notification, now + CombineWindow);
    }

    public void QueueEmail(NotificationEmail email, Recipient recipient)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(recipient);

        if (string.IsNullOrWhiteSpace(recipient.Email))
        {
            return;
        }

        var links = unsubscribeLinks.For(recipient.UserId);
        var options = new EmailOptions(recipient.PreferredLanguage, links.OneClickUrl, links.PageUrl);

        try
        {
            email.EnqueueTo(emailOutbox, new EmailRecipient(recipient.Email, recipient.DisplayName), options);
        }
        catch (ArgumentException)
        {
            // A stored address the outbox refuses must not undo the caller's change; the in-app
            // notification is still added. The address is never logged.
            logger.LogWarning(
                "A {Template} email for user {UserId} was skipped: the stored address is not valid.",
                email.TemplateName,
                recipient.UserId);
        }
    }
}
