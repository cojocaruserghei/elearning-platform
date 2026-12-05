using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Infrastructure.Email;

/// <summary>
/// One queued email (spec 009 data-model.md). It belongs to the email infrastructure, not the domain.
/// The address and name are personal data; <see cref="ModelJson"/> is cleared once the email is Sent
/// or Failed, and <see cref="LastError"/> never holds the address or the server's full reply.
/// </summary>
public sealed class OutgoingEmail
{
    public const int TemplateMaxLength = 100;
    public const int ToAddressMaxLength = 256;
    public const int ToNameMaxLength = 200;
    public const int LanguageMaxLength = 2;
    public const int UnsubscribeUrlMaxLength = 2048;
    public const int LastErrorMaxLength = 500;

    public const string InterruptedError = "Interrupted; outcome unknown";

    private OutgoingEmail()
    {
    }

    public Guid Id { get; private set; }

    public string Template { get; private set; } = string.Empty;

    public string ToAddress { get; private set; } = string.Empty;

    public string? ToName { get; private set; }

    public string Language { get; private set; } = EmailLanguages.En;

    /// <summary>The camelCase JSON model. Required while Pending or Sending; null once final.</summary>
    public string? ModelJson { get; private set; }

    public string? UnsubscribeUrl { get; private set; }

    /// <summary>
    /// The footer's unsubscribe link when it differs from <see cref="UnsubscribeUrl"/> (011 research R10).
    /// Set only with <see cref="UnsubscribeUrl"/>.
    /// </summary>
    public string? UnsubscribePageUrl { get; private set; }

    /// <summary>The link the footer shows: the page URL when set, otherwise the header URL.</summary>
    public string? FooterUnsubscribeUrl => UnsubscribePageUrl ?? UnsubscribeUrl;

    public OutgoingEmailStatus Status { get; private set; }

    public int Attempts { get; private set; }

    public DateTimeOffset NextAttemptAt { get; private set; }

    /// <summary>Set while Sending: past this time the claim is considered lost (research R6).</summary>
    public DateTimeOffset? LockedUntil { get; private set; }

    public DateTimeOffset? LastAttemptAt { get; private set; }

    public string? LastError { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }

    public bool IsFinal => Status is OutgoingEmailStatus.Sent or OutgoingEmailStatus.Failed;

    public static OutgoingEmail Create(
        string template,
        string to,
        string? toName,
        string language,
        string modelJson,
        string? unsubscribeUrl,
        DateTimeOffset now,
        string? unsubscribePageUrl = null)
    {
        if (string.IsNullOrWhiteSpace(template) || template.Length > TemplateMaxLength)
        {
            throw new ArgumentException("Template is required and at most 100 characters.", nameof(template));
        }

        var address = to?.Trim();
        if (string.IsNullOrEmpty(address) || address.Length > ToAddressMaxLength)
        {
            throw new ArgumentException("Recipient address is required and at most 256 characters.", nameof(to));
        }

        var name = string.IsNullOrWhiteSpace(toName) ? null : toName.Trim();
        if (name is { Length: > ToNameMaxLength })
        {
            throw new ArgumentException("Recipient name is at most 200 characters.", nameof(toName));
        }

        if (!EmailLanguages.All.Contains(language))
        {
            throw new ArgumentException("Language must be en, ro or ru.", nameof(language));
        }

        if (string.IsNullOrWhiteSpace(modelJson))
        {
            throw new ArgumentException("Model is required.", nameof(modelJson));
        }

        if (unsubscribeUrl is not null &&
            (unsubscribeUrl.Length > UnsubscribeUrlMaxLength ||
             !Uri.TryCreate(unsubscribeUrl, UriKind.Absolute, out _)))
        {
            throw new ArgumentException(
                "Unsubscribe URL must be absolute and at most 2048 characters.",
                nameof(unsubscribeUrl));
        }

        if (unsubscribePageUrl is not null)
        {
            if (unsubscribeUrl is null)
            {
                throw new ArgumentException(
                    "An unsubscribe page URL needs an unsubscribe URL.",
                    nameof(unsubscribePageUrl));
            }

            if (unsubscribePageUrl.Length > UnsubscribeUrlMaxLength ||
                !Uri.TryCreate(unsubscribePageUrl, UriKind.Absolute, out _))
            {
                throw new ArgumentException(
                    "Unsubscribe page URL must be absolute and at most 2048 characters.",
                    nameof(unsubscribePageUrl));
            }
        }

        return new OutgoingEmail
        {
            Id = Guid.CreateVersion7(),
            Template = template,
            ToAddress = address,
            ToName = name,
            Language = language,
            ModelJson = modelJson,
            UnsubscribeUrl = unsubscribeUrl,
            UnsubscribePageUrl = unsubscribePageUrl,
            Status = OutgoingEmailStatus.Pending,
            Attempts = 0,
            NextAttemptAt = now,
            CreatedAt = now
        };
    }

    public void MarkSent(DateTimeOffset now)
    {
        EnsureSending();
        Status = OutgoingEmailStatus.Sent;
        Attempts++;
        LastAttemptAt = now;
        SentAt = now;
        LockedUntil = null;
        LastError = null;
        ModelJson = null;
    }

    public void MarkFailed(string error, DateTimeOffset now)
    {
        EnsureSending();
        Status = OutgoingEmailStatus.Failed;
        Attempts++;
        LastAttemptAt = now;
        LockedUntil = null;
        LastError = Truncate(error);
        ModelJson = null;
    }

    public void ScheduleRetry(string error, DateTimeOffset nextAttemptAt, DateTimeOffset now)
    {
        EnsureSending();
        Status = OutgoingEmailStatus.Pending;
        Attempts++;
        LastAttemptAt = now;
        NextAttemptAt = nextAttemptAt;
        LockedUntil = null;
        LastError = Truncate(error);
    }

    /// <summary>
    /// A claim whose lock passed: the send may or may not have reached the server, so the email is
    /// Failed rather than sent twice (research R6).
    /// </summary>
    public void MarkInterrupted(DateTimeOffset now)
    {
        EnsureSending();
        Status = OutgoingEmailStatus.Failed;
        LastAttemptAt = now;
        LockedUntil = null;
        LastError = InterruptedError;
        ModelJson = null;
    }

    /// <summary>
    /// Marks the row claimed, as the store's SQL claim does. Used for in-memory processing and tests.
    /// </summary>
    public void Claim(DateTimeOffset lockedUntil)
    {
        if (Status != OutgoingEmailStatus.Pending)
        {
            throw new InvalidOperationException($"Only a Pending email can be claimed (was {Status}).");
        }

        Status = OutgoingEmailStatus.Sending;
        LockedUntil = lockedUntil;
    }

    private void EnsureSending()
    {
        if (Status != OutgoingEmailStatus.Sending)
        {
            throw new InvalidOperationException($"Only a claimed email can change state (was {Status}).");
        }
    }

    private static string Truncate(string error)
    {
        var value = string.IsNullOrWhiteSpace(error) ? "Unknown error" : error.Trim();
        return value.Length <= LastErrorMaxLength ? value : value[..LastErrorMaxLength];
    }
}
