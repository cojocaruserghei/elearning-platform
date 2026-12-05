using EducationPlatform.Application.Common.Jobs;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Infrastructure.Email;

/// <summary>
/// Every minute (spec 009 research R3, R6): fails Sending rows whose claim expired, then sends due
/// emails until a run claims nothing or the per-minute cap is reached. It sends retries and anything
/// whose immediate job was lost.
/// </summary>
public sealed class SweepDueEmails(
    IOutgoingEmailStore store,
    EmailProcessor processor,
    TimeProvider timeProvider,
    ILogger<SweepDueEmails> logger) : IRecurringJob
{
    public const string RecurringJobId = "email.sweep";
    public const string Cron = "* * * * *";

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var recovered = await store.RecoverStuckAsync(timeProvider.GetUtcNow(), cancellationToken);
        if (recovered > 0)
        {
            logger.LogError(
                "{RecoveredCount} emails were interrupted while sending and are marked Failed.",
                recovered);
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            var result = await processor.ProcessDueAsync(cancellationToken);
            if (result.Claimed == 0 || result.CapReached)
            {
                break;
            }
        }
    }
}
