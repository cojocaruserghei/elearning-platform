using System.Collections.Concurrent;
using EducationPlatform.Infrastructure.Email;

namespace EducationPlatform.IntegrationTests.Email;

/// <summary>Accepts every email and counts how often each ID was sent. Thread-safe.</summary>
public sealed class CountingEmailSender : IEmailSender
{
    public ConcurrentDictionary<Guid, int> Counts { get; } = new();

    public async Task<IReadOnlyList<EmailSendResult>> SendAsync(
        IReadOnlyList<EmailEnvelope> envelopes,
        CancellationToken cancellationToken)
    {
        // Give the other processor a chance to run at the same time.
        await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);

        return envelopes
            .Select(envelope =>
            {
                Counts.AddOrUpdate(envelope.Id, 1, (_, count) => count + 1);
                return new EmailSendResult(envelope.Id, EmailSendOutcome.Sent, null);
            })
            .ToList();
    }
}
