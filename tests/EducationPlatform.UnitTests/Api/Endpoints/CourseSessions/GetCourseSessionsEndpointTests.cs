
using System.Text.Json;
using EducationPlatform.Api.Endpoints.CourseSessions;
using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.Models;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetCourseSessions;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.CourseSessions;

public sealed class GetCourseSessionsEndpointTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_SessionsExist_ReturnsOkWithSessions()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var sessions = new List<CourseSession>
        {
            CourseSession.Create(
                courseId,
                "Introduction to C#",
                "First lesson",
                Now.AddDays(1),
                Now.AddDays(1).AddHours(1),
                Now),

            CourseSession.Create(
                courseId,
                "Advanced C#",
                "Second lesson",
                Now.AddDays(2),
                Now.AddDays(2).AddHours(1),
                Now)
        };

        var sender = new Mock<ISender>();
        var classroomId = Guid.NewGuid();

        sender
            .Setup(x => x.Send(
                It.Is<GetCourseSessionsQuery>(
                    query => query.CourseId == courseId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseSessionsResult.Success(
                sessions,
                new Dictionary<Guid, SessionClassroomSummary>
                {
                    [sessions[0].Id] = new(sessions[0].Id, classroomId, HasChat: true)
                }));

        var endpoint = Factory.Create<GetCourseSessionsEndpoint>(
            sender.Object);
        endpoint.HttpContext.Request.RouteValues["CourseId"] = courseId;

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        // Act
        await endpoint.HandleAsync(CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status200OK,
            endpoint.HttpContext.Response.StatusCode);

        responseBody.Position = 0;

        var response =
            await JsonSerializer.DeserializeAsync<GetCourseSessionsResponse>(
                responseBody,
                new JsonSerializerOptions(JsonSerializerDefaults.Web),
                cancellationToken: CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(2, response.Sessions.Count);

        var first = response.Sessions[0];
        Assert.Equal(sessions[0].Id, first.Id);
        Assert.Equal(courseId, first.CourseId);
        Assert.Equal("Introduction to C#", first.Title);
        Assert.Equal("First lesson", first.Description);
        Assert.Equal(CourseSessionStatus.Scheduled.ToString(), first.Status);
        // 017 contracts/sessions-and-chat-api.md.
        Assert.Equal(classroomId, first.ClassroomId);
        Assert.True(first.HasChat);

        var second = response.Sessions[1];
        Assert.Equal(sessions[1].Id, second.Id);
        Assert.Equal("Advanced C#", second.Title);
        Assert.Null(second.ClassroomId);
        Assert.False(second.HasChat);

        sender.Verify(
            x => x.Send(
                It.Is<GetCourseSessionsQuery>(
                    query => query.CourseId == courseId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_NoSessionsExist_ReturnsOkWithEmptyCollection()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<GetCourseSessionsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                GetCourseSessionsResult.Success(
                    Array.Empty<CourseSession>()));

        var endpoint = Factory.Create<GetCourseSessionsEndpoint>(
            sender.Object);

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;
        endpoint.HttpContext.Request.RouteValues["CourseId"] = Guid.NewGuid();
        // Act
        await endpoint.HandleAsync(CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status200OK,
            endpoint.HttpContext.Response.StatusCode);

        responseBody.Position = 0;

        var response =
            await JsonSerializer.DeserializeAsync<GetCourseSessionsResponse>(
                responseBody,
                new JsonSerializerOptions(JsonSerializerDefaults.Web),
                cancellationToken: CancellationToken.None);

        Assert.NotNull(response);
        Assert.Empty(response.Sessions);
    }

    [Fact]
    public async Task Handle_UserIsForbidden_ReturnsForbidden()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<GetCourseSessionsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                GetCourseSessionsResult.Failure(
                    GetCourseSessionsError.Forbidden));

        var endpoint = Factory.Create<GetCourseSessionsEndpoint>(
            sender.Object);
        endpoint.HttpContext.Request.RouteValues["CourseId"] = Guid.NewGuid();
        // Act
        await endpoint.HandleAsync(CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status403Forbidden,
            endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Handle_CourseDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<GetCourseSessionsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                GetCourseSessionsResult.Failure(
                    GetCourseSessionsError.CourseNotFound));

        var endpoint = Factory.Create<GetCourseSessionsEndpoint>(
            sender.Object);

        endpoint.HttpContext.Request.RouteValues["CourseId"] = Guid.NewGuid();
        // Act
        await endpoint.HandleAsync(CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status404NotFound,
            endpoint.HttpContext.Response.StatusCode);
    }
}
