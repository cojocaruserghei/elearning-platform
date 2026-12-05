namespace EducationPlatform.Infrastructure.Email;

/// <summary>Set-based access to the <c>OutgoingEmails</c> table (spec 009 research R6, R7, FR-008).</summary>
public interface IOutgoingEmailStore
{
    /// <summary>
    /// Claims up to <paramref name="limit"/> due Pending rows with <c>FOR UPDATE SKIP LOCKED</c>, so
    /// two processors never get the same row. Claimed rows are Sending until <paramref name="lockedUntil"/>.
    /// </summary>
    Task<IReadOnlyList<OutgoingEmail>> ClaimDueAsync(
        int limit,
        DateTimeOffset now,
        DateTimeOffset lockedUntil,
        CancellationToken cancellationToken);

    /// <summary>Rows whose last attempt is at or after <paramref name="since"/> (the per-minute cap).</summary>
    Task<int> CountAttemptsSinceAsync(DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>
    /// Writes a claimed row's outcome, only while the row is still Sending. Returns false when the
    /// row was recovered as interrupted in the meantime.
    /// </summary>
    Task<bool> SaveOutcomeAsync(OutgoingEmail email, CancellationToken cancellationToken);

    /// <summary>Marks Sending rows whose lock has passed as Failed ("Interrupted; outcome unknown").</summary>
    Task<int> RecoverStuckAsync(DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Deletes Sent and Failed rows whose last attempt is before <paramref name="cutoff"/>.</summary>
    Task<int> DeleteFinishedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);
}
