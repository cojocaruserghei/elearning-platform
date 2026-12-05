namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary><c>DailyDigest</c> (data-model.md "Payloads"). <see cref="Date"/> is <c>yyyy-MM-dd</c>, UTC.</summary>
public sealed record DailyDigestPayload(
    string Date,
    IReadOnlyList<DigestSessionItem> Teaching,
    IReadOnlyList<DigestSessionItem> Attending);

/// <summary>One session in a digest.</summary>
public sealed record DigestSessionItem(
    Guid CourseId,
    string CourseTitle,
    Guid SessionId,
    string SessionTitle,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
