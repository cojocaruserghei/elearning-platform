using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Infrastructure.Email;

/// <summary>Sends due emails now. Queued once per unit of work by <see cref="EfEmailOutbox"/>.</summary>
public sealed record SendDueEmailsJob : IJob;

/// <summary>
/// Runs the processor once. It isn't retried by Hangfire (one attempt): retries live on each email row,
/// and the sweep picks up anything left.
/// </summary>
public sealed class SendDueEmailsJobHandler(EmailProcessor processor) : IJobHandler<SendDueEmailsJob>
{
    public Task HandleAsync(SendDueEmailsJob job, CancellationToken cancellationToken) =>
        processor.ProcessDueAsync(cancellationToken);
}
