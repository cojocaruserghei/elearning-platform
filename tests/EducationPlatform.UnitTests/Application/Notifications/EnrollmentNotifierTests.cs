using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Jobs.SendStudentEnrolledEmail;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>025 research R2–R5.</summary>
public sealed class EnrollmentNotifierTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Course course;
    private readonly Mock<INotificationPublisher> publisher = new();
    private readonly List<NotificationRequest> requests = [];

    public EnrollmentNotifierTests()
    {
        course = Course.Create("Algebra", null, teacherId, Now.AddDays(-10));
        publisher
            .Setup(x => x.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRequest, CancellationToken>((request, _) => requests.Add(request))
            .Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task StudentEnrolled_GoesToTheTeacherOnly_WithoutAnEmailAtPublishTime()
    {
        await Notifier().StudentEnrolledAsync(course, "Ana", false, CancellationToken.None);

        var request = Assert.Single(requests);
        Assert.Equal(NotificationType.StudentEnrolled, request.Type);
        Assert.Equal([teacherId], request.RecipientIds);
        Assert.Equal(StudentEnrolledPayload.Create(course.Id, "Algebra", "Ana", false), request.Payload);
        Assert.Null(request.Email);
    }

    [Fact]
    public async Task StudentEnrolled_ByInvitation_SaysSo()
    {
        await Notifier().StudentEnrolledAsync(course, "Ana", true, CancellationToken.None);

        Assert.True(((StudentEnrolledPayload)Assert.Single(requests).Payload).LatestViaInvitation);
    }

    [Fact]
    public async Task StudentEnrolled_CombinesPerCourse()
    {
        var other = Course.Create("Physics", null, teacherId, Now.AddDays(-10));

        await Notifier().StudentEnrolledAsync(course, "Ana", false, CancellationToken.None);
        await Notifier().StudentEnrolledAsync(other, "Ion", false, CancellationToken.None);

        Assert.Equal($"student-enrolled:{course.Id}", requests[0].CombineKey);
        Assert.Equal($"student-enrolled:{other.Id}", requests[1].CombineKey);
    }

    [Fact]
    public async Task StudentEnrolled_EmailsWhenTheWindowCloses()
    {
        await Notifier().StudentEnrolledAsync(course, "Ana", false, CancellationToken.None);

        var request = Assert.Single(requests);
        var notification = Notification.Create(teacherId, NotificationType.StudentEnrolled, "{}", Now, request.CombineKey);
        var jobs = new RecordingJobScheduler();
        request.AfterCombineWindow!.ScheduleOn(jobs, notification, Now.AddMinutes(5));

        Assert.Equal(
            (new SendStudentEnrolledEmailJob(notification.Id, teacherId), Now.AddMinutes(5)),
            Assert.Single(jobs.Scheduled));
    }

    private EnrollmentNotifier Notifier() => new(publisher.Object);
}
