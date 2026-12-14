using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Jobs.SendStudentQuestionEmail;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>029 contracts/notifications.md "Email", FR-028, FR-029.</summary>
public sealed class SendStudentQuestionEmailJobHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeNotificationRepository repository = new();
    private readonly FakeRecipientDirectory directory = new();
    private readonly RecordingEmailOutbox outbox = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<ICourseRepository> courses = new();
    private readonly Mock<ICourseQuestionRepository> questions = new();

    [Fact]
    public async Task QueuesOneEmailFromTheFinalPayload()
    {
        var (notification, payload) = Seed("Maria", language: "ro");

        await Handle(notification);

        var queued = Assert.Single(outbox.Queued);
        Assert.Equal(
            new StudentQuestionEmail("Maria", payload.CourseId, "Algebra", 3, "Ana", true, payload.LatestQuestionId),
            queued.Message);
        Assert.Equal("StudentQuestion", queued.Template);
        Assert.Equal("ro", queued.Options?.Language);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EmailTurnedOff_SendsNothing()
    {
        await AssertNothingSentAsync(Seed("Maria", emailEnabled: false).Notification);
    }

    [Fact]
    public async Task NotificationGone_OrRecipientInactive_SendsNothing()
    {
        var gone = Seed("Maria").Notification;
        repository.Rows.Clear();
        await AssertNothingSentAsync(gone);

        var inactive = Seed("Ion").Notification;
        directory.Active.Clear();
        await AssertNothingSentAsync(inactive);
    }

    [Fact]
    public async Task FormerTeacher_GetsNothing()
    {
        var (notification, payload) = Seed("Maria");
        SetCourse(payload.CourseId, Guid.NewGuid());

        await AssertNothingSentAsync(notification);
    }

    [Fact]
    public async Task LatestQuestionDeleted_SendsOnlyWhenAnotherOneWaits()
    {
        var (notification, payload) = Seed("Maria", questionExists: false);

        await AssertNothingSentAsync(notification);

        questions
            .Setup(x => x.CountWaitingInCourseAsync(payload.CourseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        await Handle(notification);
        Assert.Single(outbox.Queued);
    }

    private (Notification Notification, StudentQuestionPayload Payload) Seed(
        string name,
        bool emailEnabled = true,
        string? language = null,
        bool questionExists = true)
    {
        var teacher = directory.Add(name, emailEnabled, language);
        var courseId = Guid.NewGuid();
        var (question, message) = CourseQuestion.Ask(courseId, Guid.NewGuid(), "Why?", null, Now);
        SetCourse(courseId, teacher.UserId);
        questions
            .Setup(x => x.GetItemAsync(courseId, question.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(questionExists ? new QuestionListItem(question, message.Text, null, false) : null);

        var payload = new StudentQuestionPayload(courseId, "Algebra", 3, "Ana", true, question.Id);
        var notification = Notification.Create(
            teacher.UserId,
            NotificationType.StudentQuestion,
            NotificationPayloads.Serialize(payload),
            Now,
            QuestionNotifier.StudentQuestionCombineKey(courseId));
        repository.Rows.Add(notification);
        return (notification, payload);
    }

    private void SetCourse(Guid courseId, Guid teacherId) =>
        courses
            .Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Course.Create("Algebra", null, teacherId, Now.AddDays(-10)));

    private async Task AssertNothingSentAsync(Notification notification)
    {
        await Handle(notification);

        Assert.Empty(outbox.Queued);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private Task Handle(Notification notification) =>
        new SendStudentQuestionEmailJobHandler(
                repository,
                directory,
                courses.Object,
                questions.Object,
                Publisher(),
                unitOfWork.Object)
            .HandleAsync(
                new SendStudentQuestionEmailJob(notification.Id, notification.UserId),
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
