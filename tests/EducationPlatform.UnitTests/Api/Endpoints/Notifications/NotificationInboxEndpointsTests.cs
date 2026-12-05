using System.Text.Json;
using EducationPlatform.Api.Endpoints.Notifications;
using EducationPlatform.Api.Endpoints.Notifications.DTO;
using EducationPlatform.Application.Notifications.DTO;
using EducationPlatform.Application.Notifications.UseCases.Commands.MarkAllNotificationsRead;
using EducationPlatform.Application.Notifications.UseCases.Commands.MarkNotificationRead;
using EducationPlatform.Application.Notifications.UseCases.Queries.GetMyNotifications;
using EducationPlatform.Application.Notifications.UseCases.Queries.GetUnreadCount;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Notifications;

public sealed class NotificationInboxEndpointsTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task GetMyNotifications_ReturnsTypeNameAndPayloadObject()
    {
        var id = Guid.NewGuid();
        var createdAt = new DateTimeOffset(2026, 12, 5, 9, 12, 0, TimeSpan.Zero);
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<GetMyNotificationsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyNotificationsResult.Success(
                [new NotificationItem(id, NotificationType.SessionRescheduled, "{\"courseTitle\":\"Algebra I\",\"reason\":\"Ill\"}", createdAt, null)],
                37,
                1,
                20));

        var endpoint = Factory.Create<GetMyNotificationsEndpoint>(sender.Object);
        using var body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;

        await endpoint.HandleAsync(new GetMyNotificationsRequest(), CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        body.Position = 0;
        using var json = await JsonDocument.ParseAsync(body);
        var root = json.RootElement;
        // The test factory's serializer may not camelCase; the app's does (FastEndpoints defaults).
        Assert.Equal(37, Prop(root, "totalCount").GetInt32());
        Assert.Equal(2, Prop(root, "totalPages").GetInt32());
        var item = Prop(root, "items")[0];
        Assert.Equal(id, Prop(item, "id").GetGuid());
        Assert.Equal("SessionRescheduled", Prop(item, "type").GetString());
        Assert.Equal("Algebra I", Prop(item, "payload").GetProperty("courseTitle").GetString());
        Assert.Equal(JsonValueKind.Null, Prop(item, "readAt").ValueKind);
        sender.Verify(x => x.Send(It.Is<GetMyNotificationsQuery>(q => q.PageNumber == 1 && q.PageSize == 20), It.IsAny<CancellationToken>()));
    }

    private static JsonElement Prop(JsonElement element, string name) =>
        element.EnumerateObject().Single(property => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)).Value;

    [Fact]
    public async Task GetUnreadCount_ReturnsTheCount()
    {
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<GetUnreadCountQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetUnreadCountResult.Success(3));

        var endpoint = Factory.Create<GetUnreadCountEndpoint>(sender.Object);
        using var body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;

        await endpoint.HandleAsync(CancellationToken.None);

        body.Position = 0;
        var response = await JsonSerializer.DeserializeAsync<UnreadCountResponse>(body, Web);
        Assert.Equal(3, response!.Count);
    }

    [Fact]
    public async Task MarkRead_Success_IsNoContent()
    {
        var id = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<MarkNotificationReadCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MarkNotificationReadResult.Success());

        var endpoint = Factory.Create<MarkNotificationReadEndpoint>(sender.Object);
        endpoint.HttpContext.Request.RouteValues["id"] = id;

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(x => x.Send(It.Is<MarkNotificationReadCommand>(c => c.NotificationId == id), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task MarkRead_NotFound_Is404()
    {
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<MarkNotificationReadCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MarkNotificationReadResult.Failure(MarkNotificationReadError.NotFound));

        var endpoint = Factory.Create<MarkNotificationReadEndpoint>(sender.Object);
        endpoint.HttpContext.Request.RouteValues["id"] = Guid.NewGuid();

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task MarkAllRead_Success_IsNoContent()
    {
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<MarkAllNotificationsReadCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MarkAllNotificationsReadResult.Success(0));

        var endpoint = Factory.Create<MarkAllNotificationsReadEndpoint>(sender.Object);

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Forbidden_Is403()
    {
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<GetUnreadCountQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetUnreadCountResult.Failure(GetUnreadCountError.Forbidden));

        var endpoint = Factory.Create<GetUnreadCountEndpoint>(sender.Object);

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, endpoint.HttpContext.Response.StatusCode);
    }
}
