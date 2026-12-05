using EducationPlatform.Infrastructure.Email;

namespace EducationPlatform.UnitTests.Infrastructure.Email;

/// <summary>An in-memory <see cref="IOutgoingEmailStore"/> that claims like the SQL version.</summary>
internal sealed class FakeOutgoingEmailStore : IOutgoingEmailStore
{
    public List<OutgoingEmail> Rows { get; } = [];

    public int? LastClaimLimit { get; private set; }

    public Task<IReadOnlyList<OutgoingEmail>> ClaimDueAsync(
        int limit, DateTimeOffset now, DateTimeOffset lockedUntil, CancellationToken cancellationToken)
    {
        LastClaimLimit = limit;
        var claimed = Rows
            .Where(row => row.Status == OutgoingEmailStatus.Pending && row.NextAttemptAt <= now)
            .OrderBy(row => row.NextAttemptAt)
            .Take(limit)
            .ToList();

        claimed.ForEach(row => row.Claim(lockedUntil));
        return Task.FromResult<IReadOnlyList<OutgoingEmail>>(claimed);
    }

    public Task<int> CountAttemptsSinceAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        Task.FromResult(Rows.Count(row => row.LastAttemptAt >= since) + ExtraRecentAttempts);

    public int ExtraRecentAttempts { get; set; }

    public Task<bool> SaveOutcomeAsync(OutgoingEmail email, CancellationToken cancellationToken) =>
        Task.FromResult(true);

    public Task<int> RecoverStuckAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var stuck = Rows.Where(row => row.Status == OutgoingEmailStatus.Sending && row.LockedUntil < now).ToList();
        stuck.ForEach(row => row.MarkInterrupted(now));
        return Task.FromResult(stuck.Count);
    }

    public Task<int> DeleteFinishedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken) =>
        Task.FromResult(Rows.RemoveAll(row => row.IsFinal && row.LastAttemptAt < cutoff));
}

/// <summary>Returns the outcome chosen per call, and keeps every envelope it was given.</summary>
internal sealed class FakeEmailSender : IEmailSender
{
    public List<EmailEnvelope> Sent { get; } = [];

    public Func<EmailEnvelope, EmailSendResult>? Respond { get; set; }

    public Task<IReadOnlyList<EmailSendResult>> SendAsync(
        IReadOnlyList<EmailEnvelope> envelopes, CancellationToken cancellationToken)
    {
        Sent.AddRange(envelopes);
        var results = envelopes
            .Select(envelope => Respond?.Invoke(envelope) ?? new EmailSendResult(envelope.Id, EmailSendOutcome.Sent, null))
            .ToList();
        return Task.FromResult<IReadOnlyList<EmailSendResult>>(results);
    }
}

/// <summary>Renders "subject|language" and records each call.</summary>
internal sealed class FakeEmailRenderer : IEmailTemplateRenderer
{
    public List<(string Template, string Language)> Calls { get; } = [];

    public HashSet<string> Broken { get; } = [];

    /// <summary>The footer unsubscribe URL each render was given.</summary>
    public List<string?> UnsubscribeUrls { get; } = [];

    public RenderedEmail Render(string template, string language, string modelJson, string? unsubscribeUrl)
    {
        Calls.Add((template, language));
        UnsubscribeUrls.Add(unsubscribeUrl);
        if (Broken.Contains(template))
        {
            throw new EmailRenderException($"Email template {template}/{language}.html is missing.");
        }

        return new RenderedEmail($"{template}|{language}", "<p>html</p>", "text");
    }
}
