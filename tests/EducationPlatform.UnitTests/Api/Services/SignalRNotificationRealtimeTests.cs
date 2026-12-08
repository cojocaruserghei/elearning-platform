using System.Text.Json;
using EducationPlatform.Api.Endpoints.Notifications.DTO;
using EducationPlatform.Api.Hubs;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Notifications.DTO;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Api.Services;

/// <summary>022 contracts/notifications-hub.md: each message goes to its recipient only.</summary>
public sealed class SignalRNotificationRealtimeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private readonly RecordingHubClients clients = new();
    private readonly Mock<IHubContext<NotificationsHub>> hubContext = new();

    public SignalRNotificationRealtimeTests()
    {
        var hubClients = new Mock<IHubClients>();
        hubClients.Setup(all => all.User(It.IsAny<string>())).Returns<string>(userId => clients.User(userId));
        hubContext.SetupGet(context => context.Clients).Returns(hubClients.Object);
    }

    [Fact]
    public async Task Created_SendsNotificationReceived_ToEachRecipient()
    {
        var first = Push(Guid.NewGuid(), NotificationType.SessionStarted, """{"sessionId":"s1","classroomId":"c1"}""");
        var second = Push(Guid.NewGuid(), NotificationType.MaterialAdded, """{"count":1}""");

        await Realtime().NotificationsCreatedAsync([first, second]);

        Assert.Equal(2, clients.Sent.Count);
        var message = Assert.Single(clients.To($"user:{first.UserId}", "NotificationReceived"));
        var body = Assert.IsType<NotificationResponse>(Assert.Single(message.Arguments));
        Assert.Equal(first.Notification.Id, body.Id);
        Assert.Equal("SessionStarted", body.Type);
        Assert.Equal(JsonValueKind.Object, body.Payload.ValueKind);
        Assert.Equal("c1", body.Payload.GetProperty("classroomId").GetString());
        Assert.Equal(Now, body.CreatedAt);
        Assert.Null(body.ReadAt);
        Assert.Single(clients.To($"user:{second.UserId}", "NotificationReceived"));
    }

    [Fact]
    public async Task Updated_SendsNotificationUpdated()
    {
        var item = Push(Guid.NewGuid(), NotificationType.MaterialAdded, """{"count":2}""");

        await Realtime().NotificationsUpdatedAsync([item]);

        var message = Assert.Single(clients.Sent);
        Assert.Equal($"user:{item.UserId}", message.Target);
        Assert.Equal("NotificationUpdated", message.Method);
        var body = Assert.IsType<NotificationResponse>(Assert.Single(message.Arguments));
        Assert.Equal(2, body.Payload.GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task ReadStateChanged_SendsNotificationsRead_ToThatUserOnly()
    {
        var userId = Guid.NewGuid();

        await Realtime().ReadStateChangedAsync(userId);

        var message = Assert.Single(clients.Sent);
        Assert.Equal($"user:{userId}", message.Target);
        Assert.Equal("NotificationsRead", message.Method);
        Assert.Empty(message.Arguments);
    }

    [Fact]
    public async Task ReadStateChanged_SendFailure_DoesNotThrow()
    {
        var proxy = new Mock<IClientProxy>();
        proxy.Setup(client => client.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("The backplane is down."));
        var failing = new Mock<IHubClients>();
        failing.Setup(all => all.User(It.IsAny<string>())).Returns(proxy.Object);
        hubContext.SetupGet(context => context.Clients).Returns(failing.Object);

        await Realtime().ReadStateChangedAsync(Guid.NewGuid());
    }

    private SignalRNotificationRealtime Realtime() =>
        new(hubContext.Object, NullLogger<SignalRNotificationRealtime>.Instance);

    private static RealtimeNotification Push(Guid userId, NotificationType type, string payloadJson) =>
        new(userId, new NotificationItem(Guid.NewGuid(), type, payloadJson, Now, null));
}
