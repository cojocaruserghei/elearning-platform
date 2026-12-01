using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

public sealed class LiveClassroom
{
    private LiveClassroom()
    {
    }

    public Guid Id { get; private set; }

    public Guid CourseSessionId { get; private set; }

    public LiveClassroomStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ClosedAt { get; private set; }

    public static LiveClassroom Create(
        Guid courseSessionId,
        DateTimeOffset createdAt)
    {
        if (courseSessionId == Guid.Empty)
        {
            throw new ArgumentException(
                "Course session ID cannot be empty.",
                nameof(courseSessionId));
        }

        return new LiveClassroom
        {
            Id = Guid.NewGuid(),
            CourseSessionId = courseSessionId,
            Status = LiveClassroomStatus.Open,
            CreatedAt = createdAt
        };
    }

    public void Close(DateTimeOffset closedAt)
    {
        if (Status != LiveClassroomStatus.Open)
        {
            throw new InvalidOperationException(
                "Only an open classroom can be closed.");
        }

        if (closedAt < CreatedAt)
        {
            throw new ArgumentException(
                "Classroom cannot be closed before it was created.",
                nameof(closedAt));
        }

        Status = LiveClassroomStatus.Closed;
        ClosedAt = closedAt;
    }
}
