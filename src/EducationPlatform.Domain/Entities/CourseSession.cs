using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

public sealed class CourseSession
{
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
        DateTimeOffset updatedAt)
    {
        EnsureScheduled();
        ValidateSchedule(startsAt, endsAt);

        StartsAt = startsAt;
        EndsAt = endsAt;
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

    public void Cancel(DateTimeOffset updatedAt)
    {
        EnsureScheduled();

        Status = CourseSessionStatus.Cancelled;
        UpdatedAt = updatedAt;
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
