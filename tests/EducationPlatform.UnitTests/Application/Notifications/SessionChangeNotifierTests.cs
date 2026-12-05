using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Notifications;

public sealed class SessionChangeNotifierTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset StartsAt = new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);

    private readonly Mock<IEnrollmentRepository> enrollments = new();
    private readonly Mock<INotificationPublisher> publisher = new();
    private readonly List<NotificationRequest> published = [];
    private readonly Guid[] students = [Guid.NewGuid(), Guid.NewGuid()];
    private readonly Course course = Course.Create("Algebra", null, Guid.NewGuid(), Now.AddDays(-30));
    private readonly Recipient recipient = new(Guid.NewGuid(), "ana@example.com", "Ana", null, true);

    public SessionChangeNotifierTests()
    {
        enrollments
            .Setup(repository => repository.GetActiveStudentIdsAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(students);
        publisher
            .Setup(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRequest, CancellationToken>((request, _) => published.Add(request))
            .Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task Scheduled_PublishesToActiveStudents_WithACutDescription_AndAnEmail()
    {
        var session = Session(description: new string('d', 400));

        await Notifier().SessionScheduledAsync(course, session, CancellationToken.None);

        var request = Assert.Single(published);
        Assert.Equal(NotificationType.SessionScheduled, request.Type);
        Assert.Equal(students, request.RecipientIds);
        Assert.Null(request.CombineKey);
        Assert.Null(request.DedupKey);

        var payload = Assert.IsType<SessionChangedPayload>(request.Payload);
        Assert.Equal(course.Id, payload.CourseId);
        Assert.Equal("Algebra", payload.CourseTitle);
        Assert.Equal(session.Id, payload.SessionId);
        Assert.Equal(StartsAt, payload.StartsAt);
        Assert.Equal(SessionChangedPayload.DescriptionMaxLength, payload.Description!.Length);
        Assert.Null(payload.Reason);
        Assert.Null(payload.PreviousStartsAt);

        var email = Assert.IsType<SessionScheduledEmail>(request.Email!(recipient).Message);
        Assert.Equal("Ana", email.RecipientName);
        Assert.Equal("Lesson 1", email.SessionTitle);
        Assert.Equal("2026-12-07 09:00", email.StartsAt);
        Assert.Equal("10:30", email.EndsAt);
        Assert.Equal(payload.Description, email.Description);
    }

    [Fact]
    public async Task Rescheduled_CarriesThePreviousTimesAndTheReason()
    {
        var session = Session();
        var previousStartsAt = StartsAt.AddDays(-1);

        await Notifier().SessionRescheduledAsync(
            course, session, previousStartsAt, previousStartsAt.AddHours(1), "Room change", CancellationToken.None);

        var request = Assert.Single(published);
        Assert.Equal(NotificationType.SessionRescheduled, request.Type);
        var payload = Assert.IsType<SessionChangedPayload>(request.Payload);
        Assert.Equal(previousStartsAt, payload.PreviousStartsAt);
        Assert.Equal(previousStartsAt.AddHours(1), payload.PreviousEndsAt);
        Assert.Equal("Room change", payload.Reason);
        Assert.Null(payload.Description);

        var email = Assert.IsType<SessionRescheduledEmail>(request.Email!(recipient).Message);
        Assert.Equal("2026-12-06 09:00", email.PreviousStartsAt);
        Assert.Equal("Room change", email.Reason);
    }

    [Fact]
    public async Task Cancelled_CarriesACutReason()
    {
        var session = Session();

        await Notifier().SessionCancelledAsync(course, session, new string('r', 700), CancellationToken.None);

        var request = Assert.Single(published);
        Assert.Equal(NotificationType.SessionCancelled, request.Type);
        var payload = Assert.IsType<SessionChangedPayload>(request.Payload);
        Assert.Equal(SessionChangedPayload.ReasonMaxLength, payload.Reason!.Length);

        var email = Assert.IsType<SessionCancelledEmail>(request.Email!(recipient).Message);
        Assert.Equal(payload.Reason, email.Reason);
    }

    [Fact]
    public async Task SessionEndingOnTheNextUtcDay_ShowsTheFullEnd()
    {
        var session = CourseSession.Create(
            course.Id, "Night", null, StartsAt.AddHours(14), StartsAt.AddHours(16), Now);

        await Notifier().SessionScheduledAsync(course, session, CancellationToken.None);

        var email = Assert.IsType<SessionScheduledEmail>(Assert.Single(published).Email!(recipient).Message);
        Assert.Equal("2026-12-07 23:00", email.StartsAt);
        Assert.Equal("2026-12-08 01:00", email.EndsAt);
    }

    [Fact]
    public async Task NoActiveStudents_PublishesNothing()
    {
        enrollments
            .Setup(repository => repository.GetActiveStudentIdsAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        await Notifier().SessionScheduledAsync(course, Session(), CancellationToken.None);
        await Notifier().SessionCancelledAsync(course, Session(), null, CancellationToken.None);

        Assert.Empty(published);
    }

    private SessionChangeNotifier Notifier() => new(enrollments.Object, publisher.Object);

    private CourseSession Session(string? description = null) =>
        CourseSession.Create(course.Id, "Lesson 1", description, StartsAt, StartsAt.AddMinutes(90), Now);
}
