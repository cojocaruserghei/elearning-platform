using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.UseCases.Commands.MarkAllNotificationsRead;
using EducationPlatform.Application.Notifications.UseCases.Commands.MarkNotificationRead;
using EducationPlatform.Application.Notifications.UseCases.Queries.GetMyNotifications;
using EducationPlatform.Application.Notifications.UseCases.Queries.GetUnreadCount;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>US1 handlers: list, unread count, mark read and mark all read, own notifications only.</summary>
public sealed class NotificationInboxHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid userId = Guid.NewGuid();
    private readonly Guid otherUserId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<INotificationRealtime> realtime = new();
    private readonly FakeNotificationRepository repository = new();
    private readonly TestClock clock = new(Now);

    public NotificationInboxHandlerTests()
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(true);
        currentUser.SetupGet(user => user.UserId).Returns(userId);
    }

    [Fact]
    public async Task GetMyNotifications_ReturnsOwnPageNewestFirst()
    {
        for (var minute = 0; minute < 25; minute++)
        {
            Add(userId, Now.AddMinutes(minute), $"{{\"n\":{minute}}}");
        }

        Add(otherUserId, Now.AddHours(1));

        var result = await new GetMyNotificationsQueryHandler(currentUser.Object, repository)
            .Handle(new GetMyNotificationsQuery(2, 20), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(5, result.Items!.Count);
        Assert.Equal("{\"n\":4}", result.Items[0].PayloadJson);
        Assert.All(result.Items, item => Assert.Equal(NotificationType.SessionScheduled, item.Type));
    }

    [Fact]
    public async Task GetMyNotifications_Unauthenticated_IsForbidden()
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(false);

        var result = await new GetMyNotificationsQueryHandler(currentUser.Object, repository)
            .Handle(new GetMyNotificationsQuery(), CancellationToken.None);

        Assert.Equal(GetMyNotificationsError.Forbidden, result.Error);
    }

    [Fact]
    public async Task GetUnreadCount_CountsOnlyOwnUnread()
    {
        Add(userId, Now);
        Add(userId, Now).MarkRead(Now);
        Add(userId, Now);
        Add(otherUserId, Now);

        var result = await new GetUnreadCountQueryHandler(currentUser.Object, repository)
            .Handle(new GetUnreadCountQuery(), CancellationToken.None);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task MarkRead_Own_MarksAndSaves()
    {
        var notification = Add(userId, Now.AddDays(-1));

        var result = await MarkRead(notification.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(Now, notification.ReadAt);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        realtime.Verify(push => push.ReadStateChangedAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MarkRead_SignalsOnlyAfterTheSave()
    {
        var notification = Add(userId, Now.AddDays(-1));
        var calls = new List<string>();
        unitOfWork.Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("save"))
            .ReturnsAsync(1);
        realtime.Setup(push => push.ReadStateChangedAsync(userId, It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("signal"))
            .Returns(Task.CompletedTask);

        await MarkRead(notification.Id);

        Assert.Equal(["save", "signal"], calls);
    }

    [Fact]
    public async Task MarkRead_AlreadyRead_SucceedsWithoutChange()
    {
        var notification = Add(userId, Now.AddDays(-1));
        notification.MarkRead(Now.AddHours(-1));

        var result = await MarkRead(notification.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(Now.AddHours(-1), notification.ReadAt);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        VerifyNoSignal();
    }

    [Fact]
    public async Task MarkRead_AnotherUsersNotification_IsNotFound()
    {
        var notification = Add(otherUserId, Now);

        var result = await MarkRead(notification.Id);

        Assert.Equal(MarkNotificationReadError.NotFound, result.Error);
        Assert.Null(notification.ReadAt);
        VerifyNoSignal();
    }

    [Fact]
    public async Task MarkRead_UnknownId_IsNotFound()
    {
        Assert.Equal(MarkNotificationReadError.NotFound, (await MarkRead(Guid.NewGuid())).Error);
        VerifyNoSignal();
    }

    [Fact]
    public async Task MarkRead_Unauthenticated_IsForbidden_AndSignalsNothing()
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(false);

        Assert.Equal(MarkNotificationReadError.Forbidden, (await MarkRead(Guid.NewGuid())).Error);
        VerifyNoSignal();
    }

    [Fact]
    public async Task MarkAllRead_MarksOnlyOwnUnread()
    {
        var own = Add(userId, Now.AddDays(-1));
        var alreadyRead = Add(userId, Now.AddDays(-1));
        alreadyRead.MarkRead(Now.AddHours(-2));
        var others = Add(otherUserId, Now.AddDays(-1));

        var result = await new MarkAllNotificationsReadCommandHandler(currentUser.Object, repository, realtime.Object, clock)
            .Handle(new MarkAllNotificationsReadCommand(), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Marked);
        Assert.Equal(Now, own.ReadAt);
        Assert.Equal(Now.AddHours(-2), alreadyRead.ReadAt);
        Assert.Null(others.ReadAt);
        realtime.Verify(push => push.ReadStateChangedAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MarkAllRead_NothingUnread_SignalsNothing()
    {
        Add(userId, Now.AddDays(-1)).MarkRead(Now.AddHours(-2));

        var result = await new MarkAllNotificationsReadCommandHandler(currentUser.Object, repository, realtime.Object, clock)
            .Handle(new MarkAllNotificationsReadCommand(), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(0, result.Marked);
        VerifyNoSignal();
    }

    [Fact]
    public async Task MarkAllRead_Unauthenticated_IsForbidden()
    {
        currentUser.SetupGet(user => user.UserId).Returns((Guid?)null);

        var result = await new MarkAllNotificationsReadCommandHandler(currentUser.Object, repository, realtime.Object, clock)
            .Handle(new MarkAllNotificationsReadCommand(), CancellationToken.None);

        Assert.Equal(MarkAllNotificationsReadError.Forbidden, result.Error);
        VerifyNoSignal();
    }

    private void VerifyNoSignal() =>
        realtime.Verify(
            push => push.ReadStateChangedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

    private Task<MarkNotificationReadResult> MarkRead(Guid id) =>
        new MarkNotificationReadCommandHandler(currentUser.Object, repository, unitOfWork.Object, realtime.Object, clock)
            .Handle(new MarkNotificationReadCommand(id), CancellationToken.None);

    private Notification Add(Guid owner, DateTimeOffset createdAt, string payload = "{}")
    {
        var notification = Notification.Create(owner, NotificationType.SessionScheduled, payload, createdAt);
        repository.Rows.Add(notification);
        return notification;
    }
}
