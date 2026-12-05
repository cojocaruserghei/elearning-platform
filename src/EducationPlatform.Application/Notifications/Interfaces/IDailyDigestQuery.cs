using EducationPlatform.Application.Notifications.Payloads;

namespace EducationPlatform.Application.Notifications.Interfaces;

/// <summary>One user's sessions in the digest window: those they teach and those they attend.</summary>
public sealed record DigestEntry(
    Guid UserId,
    IReadOnlyList<DigestSessionItem> Teaching,
    IReadOnlyList<DigestSessionItem> Attending);

public interface IDailyDigestQuery
{
    /// <summary>
    /// Every user with a Scheduled or Live session starting in [<paramref name="from"/>,
    /// <paramref name="to"/>) in a course that isn't Archived: the course's teacher, and its Active
    /// students. Users are ordered by ID and sessions by start time (research R6).
    /// </summary>
    Task<IReadOnlyList<DigestEntry>> GetDigestAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default);
}
