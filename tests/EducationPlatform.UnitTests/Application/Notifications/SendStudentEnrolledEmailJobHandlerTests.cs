using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Jobs.SendStudentEnrolledEmail;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>The combined <c>StudentEnrolled</c> email (025 research R5).</summary>
public sealed class SendStudentEnrolledEmailJobHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeNotificationRepository repository = new();
    private readonly FakeRecipientDirectory directory = new();
    private readonly RecordingEmailOutbox outbox = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Guid courseId = Guid.NewGuid();

    [Fact]
    public async Task QueuesOneEmailFromTheFinalPayload()
    {
        var teacher = directory.Add("Maria", language: "ro");
        var notification = Add(teacher.UserId, new StudentEnrolledPayload(courseId, "Algebra", 3, "Ana", false));

        await Handle(notification);

        var queued = Assert.Single(outbox.Queued);
        Assert.Equal(new StudentEnrolledEmail("Maria", courseId, "Algebra", 3, "Ana", false), queued.Message);
        Assert.Equal("StudentEnrolled", queued.Template);
        Assert.Equal("ro", queued.Options?.Language);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EmailTurnedOff_SendsNothing()
    {
        var teacher = directory.Add("Maria", emailEnabled: false);

        await Handle(Add(teacher.UserId, StudentEnrolledPayload.Create(courseId, "Algebra", "Ana", false)));

        Assert.Empty(outbox.Queued);
    }

    [Fact]
    public async Task NotificationGone_TeacherInactive_OrAnotherType_SendsNothing()
    {
        var teacher = directory.Add("Maria");
        var gone = Add(teacher.UserId, StudentEnrolledPayload.Create(courseId, "Algebra", "Ana", false));
        repository.Rows.Clear();

        await Handle(gone);
        await Handle(Add(Guid.NewGuid(), StudentEnrolledPayload.Create(courseId, "Algebra", "Ana", false)));
        await Handle(Add(
            teacher.UserId,
            MaterialAddedPayload.Create(courseId, "Algebra", 1, "Week 1"),
            NotificationType.MaterialAdded));

        Assert.Empty(outbox.Queued);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private Notification Add(
        Guid userId,
        object payload,
        NotificationType type = NotificationType.StudentEnrolled)
    {
        var notification = Notification.Create(
            userId,
            type,
            NotificationPayloads.Serialize(payload),
            Now,
            EnrollmentNotifier.StudentEnrolledCombineKey(courseId));
        repository.Rows.Add(notification);
        return notification;
    }

    private Task Handle(Notification notification)
    {
        var publisher = new NotificationPublisher(
            repository,
            directory,
            outbox,
            new FakeUnsubscribeLinks(),
            new RecordingJobScheduler(),
            new TestClock(Now),
            NullLogger<NotificationPublisher>.Instance);

        return new SendStudentEnrolledEmailJobHandler(repository, directory, publisher, unitOfWork.Object)
            .HandleAsync(new SendStudentEnrolledEmailJob(notification.Id, notification.UserId), CancellationToken.None);
    }
}
