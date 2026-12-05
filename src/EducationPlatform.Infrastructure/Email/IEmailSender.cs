namespace EducationPlatform.Infrastructure.Email;

/// <summary>One email ready to hand to the mail server.</summary>
public sealed record EmailEnvelope(
    Guid Id,
    string ToAddress,
    string? ToName,
    RenderedEmail Content,
    string? UnsubscribeUrl);

public enum EmailSendOutcome
{
    Sent,
    Transient,
    Permanent
}

/// <summary>
/// The outcome for one email. <paramref name="Error"/> names the exception type and SMTP status code
/// only, never the address or the server's full reply (research R4).
/// </summary>
public sealed record EmailSendResult(Guid Id, EmailSendOutcome Outcome, string? Error);

/// <summary>Sends a batch of emails over one connection.</summary>
public interface IEmailSender
{
    /// <summary>Returns one result per envelope, in the same order.</summary>
    Task<IReadOnlyList<EmailSendResult>> SendAsync(
        IReadOnlyList<EmailEnvelope> envelopes,
        CancellationToken cancellationToken);
}
