using EducationPlatform.Application.Common.Jobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Email;

/// <summary>Deletes Sent and Failed emails older than <c>Email:Retention</c> (spec 009 FR-008).</summary>
public sealed class CleanupOutgoingEmails(
    IOutgoingEmailStore store,
    TimeProvider timeProvider,
    IOptions<EmailSettings> options,
    ILogger<CleanupOutgoingEmails> logger) : IRecurringJob
{
    public const string RecurringJobId = "email.cleanup";
    public const string Cron = "30 3 * * *";

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow() - options.Value.Retention;
        var deleted = await store.DeleteFinishedBeforeAsync(cutoff, cancellationToken);

        logger.LogInformation(
            "Deleted {DeletedCount} sent or failed emails older than {Retention}.",
            deleted,
            options.Value.Retention);
    }
}
