using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Jobs.SendMaterialAddedEmail;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>The combined <c>MaterialAdded</c> email (011 research R7, 012 research R7).</summary>
public sealed class SendMaterialAddedEmailJobHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeNotificationRepository repository = new();
    private readonly FakeRecipientDirectory directory = new();
    private readonly RecordingEmailOutbox outbox = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Guid courseId = Guid.NewGuid();

    [Fact]
    public async Task QueuesOneEmailWithTheCombinedCount()
    {
        var ana = directory.Add("Ana", language: "ru");
        var notification = Add(ana.UserId, MaterialAddedPayload.Create(courseId, "Chemistry", 3, "Week 3"));

        await Handle(notification);

        var queued = Assert.Single(outbox.Queued);
        Assert.Equal(new MaterialAddedEmail("Ana", courseId, "Chemistry", 3, "Week 3"), queued.Message);
        Assert.Equal("MaterialAdded", queued.Template);
        Assert.Equal("ru", queued.Options?.Language);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EmailTurnedOff_SendsNothing()
    {
        var ana = directory.Add("Ana", emailEnabled: false);

        await Handle(Add(ana.UserId, MaterialAddedPayload.Create(courseId, "Chemistry", 1, "Week 1")));

        Assert.Empty(outbox.Queued);
    }

    [Fact]
    public async Task NotificationGone_OrRecipientGone_SendsNothing()
    {
        var ana = directory.Add("Ana");
        var notification = Add(ana.UserId, MaterialAddedPayload.Create(courseId, "Chemistry", 1, "Week 1"));
        repository.Rows.Clear();

        await Handle(notification);
        await Handle(Add(Guid.NewGuid(), MaterialAddedPayload.Create(courseId, "Chemistry", 1, "Week 1")));

        Assert.Empty(outbox.Queued);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private Notification Add(Guid userId, MaterialAddedPayload payload)
    {
        var notification = Notification.Create(
            userId,
            NotificationType.MaterialAdded,
            NotificationPayloads.Serialize(payload),
            Now,
            CourseContentNotifier.MaterialAddedCombineKey(courseId));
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

        return new SendMaterialAddedEmailJobHandler(repository, directory, publisher, unitOfWork.Object)
            .HandleAsync(new SendMaterialAddedEmailJob(notification.Id, notification.UserId), CancellationToken.None);
    }
}
