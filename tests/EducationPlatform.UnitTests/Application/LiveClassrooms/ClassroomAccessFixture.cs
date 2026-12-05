using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

/// <summary>A classroom of the teacher's course, and an access service the tests can point at it.</summary>
internal sealed class ClassroomAccessFixture
{
    public static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    public ClassroomAccessFixture()
    {
        Course = Course.Create("Algebra", null, TeacherId, Now.AddDays(-30));
        Session = CourseSession.Create(Course.Id, "Lesson 1", null, Now, Now.AddHours(1), Now.AddDays(-1));
        Classroom = LiveClassroom.Create(Session.Id, Now);
        AllowAsStudent();
    }

    public Guid TeacherId { get; } = Guid.NewGuid();

    public Guid StudentId { get; } = Guid.NewGuid();

    public Course Course { get; }

    public CourseSession Session { get; }

    public LiveClassroom Classroom { get; }

    public Mock<IClassroomAccessService> Service { get; } = new();

    public void AllowAsStudent() => Allow(StudentId, isModerator: false);

    public void AllowAsTeacher() => Allow(TeacherId, isModerator: true);

    public void Refuse(ClassroomAccessError error) =>
        Service
            .Setup(service => service.CheckAsync(Classroom.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ClassroomAccessResult.Failure(error));

    private void Allow(Guid userId, bool isModerator) =>
        Service
            .Setup(service => service.CheckAsync(Classroom.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ClassroomAccessResult.Success(new ClassroomAccess(Classroom, Session, Course, userId, isModerator)));
}
