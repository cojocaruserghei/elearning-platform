using System.Text.Json;
using EducationPlatform.Api.Endpoints.Notifications;
using EducationPlatform.Api.Endpoints.Notifications.DTO;
using EducationPlatform.Application.Notifications.UseCases.Commands.Unsubscribe;
using EducationPlatform.Application.Notifications.UseCases.Commands.UpdateNotificationPreferences;
using EducationPlatform.Application.Notifications.UseCases.Queries.GetNotificationPreferences;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Notifications;

/// <summary>US4 endpoint shapes. Routing, anonymity, the form body and 429 are in UnsubscribeTests.</summary>
public sealed class NotificationPreferencesEndpointsTests
{
    [Fact]
    public async Task Get_ReturnsTheChoiceAndUpdatedAt()
    {
        var updatedAt = new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero);
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<GetNotificationPreferencesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetNotificationPreferencesResult.Success(false, updatedAt));

        var endpoint = Factory.Create<GetNotificationPreferencesEndpoint>(sender.Object);
        using var body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        body.Position = 0;
        using var json = await JsonDocument.ParseAsync(body);
        Assert.False(Prop(json.RootElement, "emailNotificationsEnabled").GetBoolean());
        Assert.Equal(updatedAt, Prop(json.RootElement, "updatedAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task Put_SendsTheValue_AndReturnsNoContent()
    {
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<UpdateNotificationPreferencesCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateNotificationPreferencesResult.Success());

        var endpoint = Factory.Create<UpdateNotificationPreferencesEndpoint>(sender.Object);

        await endpoint.HandleAsync(
            new UpdateNotificationPreferencesRequest { EmailNotificationsEnabled = false },
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(x => x.Send(
            It.Is<UpdateNotificationPreferencesCommand>(c => c.EmailNotificationsEnabled == false),
            It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Put_MissingField_ReachesTheValidatorAsNull()
    {
        // The validator rejects null; ValidationExceptionHandler turns that into a 400.
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<UpdateNotificationPreferencesCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateNotificationPreferencesResult.Success());

        var endpoint = Factory.Create<UpdateNotificationPreferencesEndpoint>(sender.Object);
        await endpoint.HandleAsync(new UpdateNotificationPreferencesRequest(), CancellationToken.None);

        sender.Verify(x => x.Send(
            It.Is<UpdateNotificationPreferencesCommand>(c => c.EmailNotificationsEnabled == null),
            It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Unsubscribe_ValidToken_IsNoContent_AndPassesTheQueryToken()
    {
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<UnsubscribeCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UnsubscribeResult.Success());

        var endpoint = Factory.Create<UnsubscribeEndpoint>(
            context => context.Request.QueryString = new QueryString("?token=abc.def"),
            sender.Object);

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(x => x.Send(It.Is<UnsubscribeCommand>(c => c.Token == "abc.def"), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Unsubscribe_InvalidToken_IsTheOne400Problem()
    {
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(It.IsAny<UnsubscribeCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UnsubscribeResult.Failure(UnsubscribeError.InvalidToken));

        var endpoint = Factory.Create<UnsubscribeEndpoint>(sender.Object);
        using var body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, endpoint.HttpContext.Response.StatusCode);
        Assert.StartsWith("application/problem+json", endpoint.HttpContext.Response.ContentType);
        body.Position = 0;
        using var json = await JsonDocument.ParseAsync(body);
        Assert.Equal("Invalid unsubscribe link", Prop(json.RootElement, "title").GetString());
        sender.Verify(x => x.Send(It.Is<UnsubscribeCommand>(c => c.Token == null), It.IsAny<CancellationToken>()));
    }

    private static JsonElement Prop(JsonElement element, string name) =>
        element.EnumerateObject().Single(property => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)).Value;
}
