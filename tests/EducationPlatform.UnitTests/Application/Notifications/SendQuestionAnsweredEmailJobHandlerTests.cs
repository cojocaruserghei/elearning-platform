using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Jobs.SendQuestionAnsweredEmail;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>029 contracts/notifications.md "Email", FR-028, FR-029.</summary>
public sealed class SendQuestionAnsweredEmailJobHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeNotificationRepository repository = new();
    private readonly FakeRecipientDirectory directory = new();
    private readonly RecordingEmailOutbox outbox = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<IEnrollmentRepository> enrollments = new();
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid questionId = Guid.NewGuid();

    [Fact]
    public async Task QueuesOneEmailFromTheFinalPayload()
    {
        await Handle(Seed("Ana", language: "ru").Notification);

        var queued = Assert.Single(outbox.Queued);
        Assert.Equal(new QuestionAnsweredEmail("Ana", courseId, "Algebra", questionId, 2), queued.Message);
        Assert.Equal("QuestionAnswered", queued.Template);
        Assert.Equal("ru", queued.Options?.Language);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EmailTurnedOff_SendsNothing()
    {
        await AssertNothingSentAsync(Seed("Ana", emailEnabled: false).Notification);
    }

    [Fact]
    public async Task NotificationGone_OrRecipientInactive_SendsNothing()
    {
        var gone = Seed("Ana").Notification;
        repository.Rows.Clear();
        await AssertNothingSentAsync(gone);

        var inactive = Seed("Ion").Notification;
        directory.Active.Clear();
        await AssertNothingSentAsync(inactive);
    }

    [Fact]
    public async Task StudentWithoutAnActiveEnrollment_GetsNothing()
    {
        var (notification, enrollment) = Seed("Ana");
        enrollment.Withdraw(Now);
        await AssertNothingSentAsync(notification);

        enrollments.Reset();
        await AssertNothingSentAsync(notification);
    }

    private (Notification Notification, Enrollment Enrollment) Seed(
        string name,
        bool emailEnabled = true,
        string? language = null)
    {
        var student = directory.Add(name, emailEnabled, language);
        var enrollment = Enrollment.Create(courseId, student.UserId, Now.AddDays(-5));
        enrollments
            .Setup(x => x.GetByCourseAndStudentAsync(courseId, student.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);

        var notification = Notification.Create(
            student.UserId,
            NotificationType.QuestionAnswered,
            NotificationPayloads.Serialize(new QuestionAnsweredPayload(courseId, "Algebra", questionId, 2)),
            Now,
            QuestionNotifier.QuestionAnsweredCombineKey(questionId));
        repository.Rows.Add(notification);
        return (notification, enrollment);
    }

    private async Task AssertNothingSentAsync(Notification notification)
    {
        await Handle(notification);

        Assert.Empty(outbox.Queued);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private Task Handle(Notification notification) =>
        new SendQuestionAnsweredEmailJobHandler(
                repository,
                directory,
                enrollments.Object,
                Publisher(),
                unitOfWork.Object)
            .HandleAsync(
                new SendQuestionAnsweredEmailJob(notification.Id, notification.UserId),
                CancellationToken.None);

    private NotificationPublisher Publisher() =>
        new(
            repository,
            directory,
            outbox,
            new FakeUnsubscribeLinks(),
            new RecordingJobScheduler(),
            new TestClock(Now),
            NullLogger<NotificationPublisher>.Instance);
}
