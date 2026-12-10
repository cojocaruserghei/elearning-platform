namespace EducationPlatform.Domain.Entities;

/// <summary>
/// One change of a course's teacher by an Admin (027 data-model.md). Entries are never edited and are deleted with
/// their course.
/// </summary>
public sealed class CourseTeacherChange
{
    private CourseTeacherChange()
    {
    }

    public Guid Id { get; private set; }

    public Guid CourseId { get; private set; }

    /// <summary>The Admin who made the change.</summary>
    public Guid ChangedByUserId { get; private set; }

    public Guid PreviousTeacherId { get; private set; }

    public Guid NewTeacherId { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    public static CourseTeacherChange Create(
        Guid courseId,
        Guid changedByUserId,
        Guid previousTeacherId,
        Guid newTeacherId,
        DateTimeOffset changedAt)
    {
        ThrowIfEmpty(courseId, nameof(courseId));
        ThrowIfEmpty(changedByUserId, nameof(changedByUserId));
        ThrowIfEmpty(previousTeacherId, nameof(previousTeacherId));
        ThrowIfEmpty(newTeacherId, nameof(newTeacherId));

        if (previousTeacherId == newTeacherId)
        {
            throw new ArgumentException(
                "The new teacher must differ from the previous one.",
                nameof(newTeacherId));
        }

        return new CourseTeacherChange
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            ChangedByUserId = changedByUserId,
            PreviousTeacherId = previousTeacherId,
            NewTeacherId = newTeacherId,
            ChangedAt = changedAt
        };
    }

    private static void ThrowIfEmpty(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("A teacher change needs every ID.", parameterName);
        }
    }
}
