using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Domain.Entities;

public sealed class LiveClassroomTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_StartsOpenForTheSession()
    {
        var sessionId = Guid.NewGuid();

        var classroom = LiveClassroom.Create(sessionId, Now);

        Assert.NotEqual(Guid.Empty, classroom.Id);
        Assert.Equal(sessionId, classroom.CourseSessionId);
        Assert.Equal(LiveClassroomStatus.Open, classroom.Status);
        Assert.Equal(Now, classroom.CreatedAt);
        Assert.Null(classroom.ClosedAt);
    }

    [Fact]
    public void Create_EmptySessionId_Throws()
    {
        Assert.Throws<ArgumentException>(() => LiveClassroom.Create(Guid.Empty, Now));
    }

    [Fact]
    public void Close_OpenClassroom_ClosesAtTheGivenTime()
    {
        var classroom = LiveClassroom.Create(Guid.NewGuid(), Now);

        classroom.Close(Now.AddHours(1));

        Assert.Equal(LiveClassroomStatus.Closed, classroom.Status);
        Assert.Equal(Now.AddHours(1), classroom.ClosedAt);
    }

    [Fact]
    public void Close_AlreadyClosed_Throws()
    {
        var classroom = LiveClassroom.Create(Guid.NewGuid(), Now);
        classroom.Close(Now);

        Assert.Throws<InvalidOperationException>(() => classroom.Close(Now.AddMinutes(1)));
    }

    [Fact]
    public void Close_BeforeCreation_ThrowsAndStaysOpen()
    {
        var classroom = LiveClassroom.Create(Guid.NewGuid(), Now);

        Assert.Throws<ArgumentException>(() => classroom.Close(Now.AddSeconds(-1)));
        Assert.Equal(LiveClassroomStatus.Open, classroom.Status);
    }
}
