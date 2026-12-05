
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Domain.Entities;

public class CourseSessionTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private static CourseSession CreateSession()
    {
        return CourseSession.Create(
            Guid.NewGuid(),
            "Introduction to C#",
            "First live session",
            Now.AddDays(1),
            Now.AddDays(1).AddHours(1),
            Now);
    }

    [Fact]
    public void Create_ShouldInitializeScheduledSession()
    {
        var courseId = Guid.NewGuid();
        var startsAt = Now.AddDays(1);
        var endsAt = startsAt.AddHours(1);

        var session = CourseSession.Create(
            courseId,
            "Introduction to C#",
            "First live session",
            startsAt,
            endsAt,
            Now);

        Assert.NotEqual(Guid.Empty, session.Id);
        Assert.Equal(courseId, session.CourseId);
        Assert.Equal("Introduction to C#", session.Title);
        Assert.Equal("First live session", session.Description);
        Assert.Equal(startsAt, session.StartsAt);
        Assert.Equal(endsAt, session.EndsAt);
        Assert.Equal(CourseSessionStatus.Scheduled, session.Status);
        Assert.Equal(Now, session.CreatedAt);
        Assert.Equal(Now, session.UpdatedAt);
    }

    [Fact]
    public void Create_ShouldTrimTitleAndDescription()
    {
        var session = CourseSession.Create(
            Guid.NewGuid(),
            "  Introduction to C#  ",
            "  First live session  ",
            Now.AddDays(1),
            Now.AddDays(1).AddHours(1),
            Now);

        Assert.Equal("Introduction to C#", session.Title);
        Assert.Equal("First live session", session.Description);
    }

    [Fact]
    public void Create_ShouldRejectEmptyCourseId()
    {
        Assert.Throws<ArgumentException>(() =>
            CourseSession.Create(
                Guid.Empty,
                "Introduction to C#",
                null,
                Now.AddDays(1),
                Now.AddDays(1).AddHours(1),
                Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Create_ShouldRejectEmptyTitle(string title)
    {
        Assert.Throws<ArgumentException>(() =>
            CourseSession.Create(
                Guid.NewGuid(),
                title,
                null,
                Now.AddDays(1),
                Now.AddDays(1).AddHours(1),
                Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_ShouldRejectInvalidTimeRange(int durationHours)
    {
        var startsAt = Now.AddDays(1);
        var endsAt = startsAt.AddHours(durationHours);

        Assert.Throws<ArgumentException>(() =>
            CourseSession.Create(
                Guid.NewGuid(),
                "Introduction to C#",
                null,
                startsAt,
                endsAt,
                Now));
    }

    [Fact]
    public void Reschedule_ShouldUpdateSessionTime()
    {
        var session = CreateSession();
        var updatedAt = Now.AddHours(1);
        var newStartsAt = Now.AddDays(2);
        var newEndsAt = newStartsAt.AddHours(2);

        session.Reschedule(
            newStartsAt,
            newEndsAt,
            updatedAt);

        Assert.Equal(newStartsAt, session.StartsAt);
        Assert.Equal(newEndsAt, session.EndsAt);
        Assert.Equal(updatedAt, session.UpdatedAt);
        Assert.Equal(CourseSessionStatus.Scheduled, session.Status);
    }

    [Fact]
    public void Reschedule_ShouldRejectInvalidTimeRange()
    {
        var session = CreateSession();

        Assert.Throws<ArgumentException>(() =>
            session.Reschedule(
                Now.AddDays(2),
                Now.AddDays(1),
                Now.AddHours(1)));
    }

    [Fact]
    public void UpdateDetails_ShouldUpdateSessionInformation()
    {
        var session = CreateSession();
        var updatedAt = Now.AddHours(1);

        session.UpdateDetails(
            "Advanced C#",
            "Advanced programming concepts",
            updatedAt);

        Assert.Equal("Advanced C#", session.Title);
        Assert.Equal("Advanced programming concepts", session.Description);
        Assert.Equal(updatedAt, session.UpdatedAt);
    }

    [Fact]
    public void UpdateDetails_ShouldRejectEmptyTitle()
    {
        var session = CreateSession();

        Assert.Throws<ArgumentException>(() =>
            session.UpdateDetails("", null, Now.AddHours(1)));
    }

    [Fact]
    public void Start_ShouldChangeStatusToLive()
    {
        var session = CreateSession();
        var updatedAt = Now.AddHours(1);

        session.Start(updatedAt);

        Assert.Equal(CourseSessionStatus.Live, session.Status);
        Assert.Equal(updatedAt, session.UpdatedAt);
    }

    [Fact]
    public void Start_ShouldRejectAlreadyLiveSession()
    {
        var session = CreateSession();
        session.Start(Now.AddHours(1));

        Assert.Throws<InvalidOperationException>(() =>
            session.Start(Now.AddHours(2)));
    }

    [Fact]
    public void Complete_ShouldChangeStatusToCompleted()
    {
        var session = CreateSession();
        session.Start(Now.AddHours(1));

        var completedAt = Now.AddHours(2);
        session.Complete(completedAt);

        Assert.Equal(CourseSessionStatus.Completed, session.Status);
        Assert.Equal(completedAt, session.UpdatedAt);
    }

    [Fact]
    public void Complete_ShouldRejectScheduledSession()
    {
        var session = CreateSession();

        Assert.Throws<InvalidOperationException>(() =>
            session.Complete(Now.AddHours(1)));
    }

    [Fact]
    public void Cancel_ShouldChangeStatusToCancelled()
    {
        var session = CreateSession();
        var cancelledAt = Now.AddHours(1);

        session.Cancel(cancelledAt);

        Assert.Equal(CourseSessionStatus.Cancelled, session.Status);
        Assert.Equal(cancelledAt, session.UpdatedAt);
    }

    [Fact]
    public void Cancel_ShouldRejectLiveSession()
    {
        var session = CreateSession();
        session.Start(Now.AddHours(1));

        Assert.Throws<InvalidOperationException>(() =>
            session.Cancel(Now.AddHours(2)));
    }

    [Fact]
    public void Cancel_ShouldRejectAlreadyCancelledSession()
    {
        var session = CreateSession();
        session.Cancel(Now.AddHours(1));

        Assert.Throws<InvalidOperationException>(() =>
            session.Cancel(Now.AddHours(2)));
    }

    [Fact]
    public void CompletedSession_ShouldRejectModification()
    {
        var session = CreateSession();
        session.Start(Now.AddHours(1));
        session.Complete(Now.AddHours(2));

        Assert.Throws<InvalidOperationException>(() =>
            session.Reschedule(
                Now.AddDays(2),
                Now.AddDays(2).AddHours(1),
                Now.AddHours(3)));

        Assert.Throws<InvalidOperationException>(() =>
            session.UpdateDetails(
                "New title",
                null,
                Now.AddHours(3)));

        Assert.Throws<InvalidOperationException>(() =>
            session.Cancel(Now.AddHours(3)));
    }

    [Fact]
    public void CancelledSession_ShouldRejectModification()
    {
        var session = CreateSession();
        session.Cancel(Now.AddHours(1));

        Assert.Throws<InvalidOperationException>(() =>
            session.Reschedule(
                Now.AddDays(2),
                Now.AddDays(2).AddHours(1),
                Now.AddHours(2)));

        Assert.Throws<InvalidOperationException>(() =>
            session.UpdateDetails(
                "New title",
                null,
                Now.AddHours(2)));

        Assert.Throws<InvalidOperationException>(() =>
            session.Start(Now.AddHours(2)));
    }

    [Fact]
    public void Reschedule_WithReason_StoresTrimmedReason()
    {
        var session = CreateSession();

        session.Reschedule(Now.AddDays(2), Now.AddDays(2).AddHours(1), Now.AddHours(1), "  Room change  ");

        Assert.Equal("Room change", session.LastChangeReason);
    }

    [Fact]
    public void Cancel_WithoutReason_ClearsReason()
    {
        var session = CreateSession();
        session.Reschedule(Now.AddDays(2), Now.AddDays(2).AddHours(1), Now.AddHours(1), "Room change");

        session.Cancel(Now.AddHours(2));

        Assert.Null(session.LastChangeReason);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(null)]
    public void Cancel_BlankOrTooLongReason_Throws(string? blankReason)
    {
        var session = CreateSession();
        var reason = blankReason ?? new string('r', CourseSession.MaxChangeReasonLength + 1);

        Assert.Throws<ArgumentException>(() => session.Cancel(Now.AddHours(1), reason));
        Assert.Equal(CourseSessionStatus.Scheduled, session.Status);
    }

    [Fact]
    public void IsInStartWindow_IncludesBothEnds()
    {
        var session = CreateSession();

        Assert.False(session.IsInStartWindow(session.StartsAt.AddMinutes(-15).AddTicks(-1)));
        Assert.True(session.IsInStartWindow(session.StartsAt.AddMinutes(-15)));
        Assert.True(session.IsInStartWindow(session.EndsAt));
        Assert.False(session.IsInStartWindow(session.EndsAt.AddTicks(1)));
    }
}
