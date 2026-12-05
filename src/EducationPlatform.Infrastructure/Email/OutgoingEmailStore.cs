using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Email;

/// <inheritdoc />
public sealed class OutgoingEmailStore(EducationPlatformDbContext context) : IOutgoingEmailStore
{
    public async Task<IReadOnlyList<OutgoingEmail>> ClaimDueAsync(
        int limit,
        DateTimeOffset now,
        DateTimeOffset lockedUntil,
        CancellationToken cancellationToken)
    {
        if (limit <= 0)
        {
            return [];
        }

        const int pending = (int)OutgoingEmailStatus.Pending;
        const int sending = (int)OutgoingEmailStatus.Sending;

        return await context.OutgoingEmails
            .FromSql(
                $"""
                UPDATE "OutgoingEmails"
                SET "Status" = {sending}, "LockedUntil" = {lockedUntil}
                WHERE "Id" IN (
                    SELECT "Id" FROM "OutgoingEmails"
                    WHERE "Status" = {pending} AND "NextAttemptAt" <= {now}
                    ORDER BY "NextAttemptAt"
                    LIMIT {limit}
                    FOR UPDATE SKIP LOCKED)
                RETURNING *
                """)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAttemptsSinceAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        context.OutgoingEmails
            .CountAsync(email => email.LastAttemptAt >= since, cancellationToken);

    public async Task<bool> SaveOutcomeAsync(OutgoingEmail email, CancellationToken cancellationToken)
    {
        var updated = await context.OutgoingEmails
            .Where(row => row.Id == email.Id && row.Status == OutgoingEmailStatus.Sending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(row => row.Status, email.Status)
                    .SetProperty(row => row.Attempts, email.Attempts)
                    .SetProperty(row => row.NextAttemptAt, email.NextAttemptAt)
                    .SetProperty(row => row.LockedUntil, email.LockedUntil)
                    .SetProperty(row => row.LastAttemptAt, email.LastAttemptAt)
                    .SetProperty(row => row.LastError, email.LastError)
                    .SetProperty(row => row.SentAt, email.SentAt)
                    .SetProperty(row => row.ModelJson, email.ModelJson),
                cancellationToken);

        return updated == 1;
    }

    public Task<int> RecoverStuckAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        context.OutgoingEmails
            .Where(row => row.Status == OutgoingEmailStatus.Sending && row.LockedUntil < now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(row => row.Status, OutgoingEmailStatus.Failed)
                    .SetProperty(row => row.LastAttemptAt, now)
                    .SetProperty(row => row.LockedUntil, (DateTimeOffset?)null)
                    .SetProperty(row => row.LastError, OutgoingEmail.InterruptedError)
                    .SetProperty(row => row.ModelJson, (string?)null),
                cancellationToken);

    public Task<int> DeleteFinishedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken) =>
        context.OutgoingEmails
            .Where(row =>
                (row.Status == OutgoingEmailStatus.Sent || row.Status == OutgoingEmailStatus.Failed) &&
                row.LastAttemptAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
}
