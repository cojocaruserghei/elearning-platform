using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Email;

/// <summary>What one <see cref="EmailProcessor.ProcessDueAsync"/> run did.</summary>
public sealed record EmailProcessResult(int Claimed, bool CapReached);

/// <summary>
/// Sends due emails (spec 009 research R3, R4, R7): checks the per-minute cap, claims a batch, renders
/// each email in its stored language, sends the batch over one connection, and records each outcome.
/// Logs carry the email ID and template only, never the address or model.
/// </summary>
public sealed class EmailProcessor(
    IOutgoingEmailStore store,
    IEmailTemplateRenderer renderer,
    IEmailSender sender,
    TimeProvider timeProvider,
    IOptions<EmailSettings> options,
    ILogger<EmailProcessor> logger)
{
    public static readonly TimeSpan CapWindow = TimeSpan.FromMinutes(1);

    public async Task<EmailProcessResult> ProcessDueAsync(CancellationToken cancellationToken)
    {
        var sending = options.Value.Sending;
        var now = timeProvider.GetUtcNow();

        var attempted = await store.CountAttemptsSinceAsync(now - CapWindow, cancellationToken);
        var remaining = sending.MaxPerMinute - attempted;
        if (remaining <= 0)
        {
            logger.LogInformation("Email sending paused: {MaxPerMinute} attempts per minute reached.", sending.MaxPerMinute);
            return new EmailProcessResult(0, CapReached: true);
        }

        var limit = Math.Min(sending.BatchSize, remaining);
        var claimed = await store.ClaimDueAsync(limit, now, now + sending.ClaimTimeout, cancellationToken);
        if (claimed.Count == 0)
        {
            return new EmailProcessResult(0, CapReached: false);
        }

        var byId = claimed.ToDictionary(email => email.Id);
        var envelopes = new List<EmailEnvelope>(claimed.Count);

        foreach (var email in claimed)
        {
            try
            {
                // The footer links to the page URL when there is one; the header keeps the one-click URL.
                var content = renderer.Render(email.Template, email.Language, email.ModelJson ?? string.Empty, email.FooterUnsubscribeUrl);
                envelopes.Add(new EmailEnvelope(email.Id, email.ToAddress, email.ToName, content, email.UnsubscribeUrl));
            }
            catch (EmailRenderException exception)
            {
                logger.LogError(exception, "Email {EmailId} ({Template}) could not be rendered.", email.Id, email.Template);
                email.MarkFailed($"{nameof(EmailRenderException)}: {exception.Message}", timeProvider.GetUtcNow());
                await SaveAsync(email);
                EmailTelemetry.RecordFailed(email.Template);
            }
        }

        if (envelopes.Count > 0)
        {
            var results = await sender.SendAsync(envelopes, cancellationToken);
            var finishedAt = timeProvider.GetUtcNow();

            foreach (var result in results)
            {
                await RecordAsync(byId[result.Id], result, finishedAt, sending);
            }
        }

        var capReached = limit == remaining && claimed.Count == limit;
        return new EmailProcessResult(claimed.Count, capReached);
    }

    private async Task RecordAsync(
        OutgoingEmail email,
        EmailSendResult result,
        DateTimeOffset now,
        SendingSettings sending)
    {
        var error = result.Error ?? "Unknown error";

        switch (result.Outcome)
        {
            case EmailSendOutcome.Sent:
                email.MarkSent(now);
                EmailTelemetry.RecordSent(email.Template);
                break;

            case EmailSendOutcome.Transient when email.Attempts + 1 < sending.MaxAttempts:
                var delay = sending.EffectiveRetryDelays[Math.Min(email.Attempts, sending.EffectiveRetryDelays.Count - 1)];
                email.ScheduleRetry(error, now + delay, now);
                logger.LogWarning(
                    "Email {EmailId} ({Template}) attempt {Attempt} failed ({Error}); retrying at {NextAttemptAt}.",
                    email.Id,
                    email.Template,
                    email.Attempts,
                    error,
                    email.NextAttemptAt);
                EmailTelemetry.RecordRetried(email.Template);
                break;

            default:
                email.MarkFailed(error, now);
                logger.LogError(
                    "Email {EmailId} ({Template}) failed after {Attempts} attempts: {Error}.",
                    email.Id,
                    email.Template,
                    email.Attempts,
                    error);
                EmailTelemetry.RecordFailed(email.Template);
                break;
        }

        await SaveAsync(email);
    }

    // The send already happened, so the outcome is written even if the job is being cancelled.
    private async Task SaveAsync(OutgoingEmail email)
    {
        if (!await store.SaveOutcomeAsync(email, CancellationToken.None))
        {
            logger.LogWarning(
                "Email {EmailId} ({Template}) was no longer Sending when its outcome was saved.",
                email.Id,
                email.Template);
        }
    }
}
