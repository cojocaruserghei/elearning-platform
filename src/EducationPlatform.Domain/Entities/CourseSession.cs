using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

public sealed class CourseSession
{
    /// <summary>The longest reason a reschedule or cancellation can carry (003 FR-014).</summary>
    public const int MaxChangeReasonLength = 500;

    /// <summary>How long before <see cref="StartsAt"/> a session can be started (003 FR-005a).</summary>
    public static readonly TimeSpan StartWindowLead = TimeSpan.FromMinutes(15);

    private CourseSession()
    {
    }

    public Guid Id { get; private set; }

    public Guid CourseId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public DateTimeOffset EndsAt { get; private set; }

    public CourseSessionStatus Status { get; private set; }

    /// <summary>
    /// Why the session was last rescheduled or cancelled. Null when it never was, or when it was cancelled
    /// without a reason (archiving its course).
    /// </summary>
    public string? LastChangeReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static CourseSession Create(
        Guid courseId,
        string title,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        DateTimeOffset createdAt)
    {
        if (courseId == Guid.Empty)
        {
            throw new ArgumentException(
                "A session must reference a course.",
                nameof(courseId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        if (endsAt <= startsAt)
        {
            throw new ArgumentException(
                "The session end time must be later than its start time.",
                nameof(endsAt));
        }

        return new CourseSession
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            Title = title.Trim(),
            Description = description?.Trim(),
            StartsAt = startsAt,
            EndsAt = endsAt,
            Status = CourseSessionStatus.Scheduled,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };
    }

    public void Reschedule(
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        DateTimeOffset updatedAt,
        string? reason = null)
    {
        EnsureScheduled();
        ValidateSchedule(startsAt, endsAt);
        var normalizedReason = NormalizeReason(reason);

        StartsAt = startsAt;
        EndsAt = endsAt;
        LastChangeReason = normalizedReason;
        UpdatedAt = updatedAt;
    }

    public void UpdateDetails(
        string title,
        string? description,
        DateTimeOffset updatedAt)
    {
        EnsureScheduled();
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        Title = title.Trim();
        Description = description?.Trim();
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Whether <paramref name="now"/> is inside the start window: from <see cref="StartWindowLead"/> before
    /// <see cref="StartsAt"/> until <see cref="EndsAt"/>, both ends included (003 FR-005a).
    /// </summary>
    public bool IsInStartWindow(DateTimeOffset now) =>
        now >= StartsAt - StartWindowLead && now <= EndsAt;

    public void Start(DateTimeOffset updatedAt)
    {
        EnsureScheduled();

        Status = CourseSessionStatus.Live;
        UpdatedAt = updatedAt;
    }

    public void Complete(DateTimeOffset updatedAt)
    {
        if (Status != CourseSessionStatus.Live)
        {
            throw new InvalidOperationException(
                "Only live sessions can be completed.");
        }

        Status = CourseSessionStatus.Completed;
        UpdatedAt = updatedAt;
    }

    public void Cancel(DateTimeOffset updatedAt, string? reason = null)
    {
        EnsureScheduled();
        var normalizedReason = NormalizeReason(reason);

        Status = CourseSessionStatus.Cancelled;
        LastChangeReason = normalizedReason;
        UpdatedAt = updatedAt;
    }

    private static string? NormalizeReason(string? reason)
    {
        if (reason is null)
        {
            return null;
        }

        var trimmed = reason.Trim();

        if (trimmed.Length == 0 || trimmed.Length > MaxChangeReasonLength)
        {
            throw new ArgumentException(
                $"A change reason must be 1 to {MaxChangeReasonLength} characters.",
                nameof(reason));
        }

        return trimmed;
    }

    private void EnsureScheduled()
    {
        if (Status != CourseSessionStatus.Scheduled)
        {
            throw new InvalidOperationException(
                "Only scheduled sessions can be modified.");
        }
    }

    private static void ValidateSchedule(
        DateTimeOffset startsAt,
        DateTimeOffset endsAt)
    {
        if (endsAt <= startsAt)
        {
            throw new ArgumentException(
                "The session end time must be later than its start time.",
                nameof(endsAt));
        }
    }
}
