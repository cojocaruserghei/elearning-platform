using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

public sealed class Course
{
    private Course()
    {
    }

    private readonly List<CourseSession> _sessions = [];

    public Guid Id { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public Guid TeacherId { get; private set; }

    public CourseStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<CourseSession> Sessions => _sessions.AsReadOnly();

    public static Course Create(
        string title,
        string? description,
        Guid teacherId,
        DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        if (teacherId == Guid.Empty)
        {
            throw new ArgumentException(
                "A course must have an assigned teacher.",
                nameof(teacherId));
        }

        return new Course
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = description?.Trim(),
            TeacherId = teacherId,
            Status = CourseStatus.Draft,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };
    }

    public void UpdateDetails(
        string title,
        string? description,
        DateTimeOffset updatedAt)
    {
        EnsureNotArchived();
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        Title = title.Trim();
        Description = description?.Trim();
        UpdatedAt = updatedAt;
    }

    public void Publish(DateTimeOffset updatedAt)
    {
        if (Status != CourseStatus.Draft)
        {
            throw new InvalidOperationException(
                "Only draft courses can be published.");
        }

        Status = CourseStatus.Published;
        UpdatedAt = updatedAt;
    }

    public void Unpublish(DateTimeOffset updatedAt)
    {
        if (Status != CourseStatus.Published)
        {
            throw new InvalidOperationException(
                "Only published courses can be unpublished.");
        }

        Status = CourseStatus.Draft;
        UpdatedAt = updatedAt;
    }

    public void Archive(DateTimeOffset updatedAt)
    {
        EnsureNotArchived();

        Status = CourseStatus.Archived;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Moves the course to another teacher (FR-006b). Whether that user is an active Teacher is checked
    /// by the caller, because users live outside this entity. Sessions and enrollments stay with the course.
    /// </summary>
    public void ReassignTeacher(Guid teacherId, DateTimeOffset updatedAt)
    {
        EnsureNotArchived();

        if (teacherId == Guid.Empty)
        {
            throw new ArgumentException(
                "A course must have an assigned teacher.",
                nameof(teacherId));
        }

        TeacherId = teacherId;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Brings an archived course back to Draft. This is the only change allowed on an archived course.
    /// </summary>
    public void Restore(DateTimeOffset updatedAt)
    {
        if (Status != CourseStatus.Archived)
        {
            throw new InvalidOperationException(
                "Only archived courses can be restored.");
        }

        Status = CourseStatus.Draft;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Guards a hard delete: only a Draft course can be deleted. Whether it has content is checked
    /// by the caller, because sessions, enrollments and materials live outside this entity.
    /// </summary>
    public void EnsureCanBeDeleted()
    {
        if (Status != CourseStatus.Draft)
        {
            throw new InvalidOperationException(
                "Only draft courses can be deleted.");
        }
    }

    private void EnsureNotArchived()
    {
        if (Status == CourseStatus.Archived)
        {
            throw new InvalidOperationException(
                "Archived courses cannot be modified.");
        }
    }
}
