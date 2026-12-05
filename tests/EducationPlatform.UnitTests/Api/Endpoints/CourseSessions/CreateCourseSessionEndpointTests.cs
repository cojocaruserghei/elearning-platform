
using System.Text.Json;
using EducationPlatform.Api.Endpoints.CourseSessions;
using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CreateCourseSession;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.CourseSessions;

public sealed class CreateCourseSessionEndpointTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_SessionSuccessfullyCreated_ReturnsCreated()
    {
        // Arrange
        var courseId = Guid.NewGuid();

        var session = CourseSession.Create(
            courseId,
            "Introduction to C#",
            "First lesson",
            Now.AddDays(1),
            Now.AddDays(1).AddHours(2),
            Now);

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<CreateCourseSessionCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCourseSessionResult.Success(session));

        var endpoint = Factory.Create<CreateCourseSessionEndpoint>(
            sender.Object);

        var request = new CreateCourseSessionRequest
        {
            CourseId = courseId,
            Title = "Introduction to C#",
            Description = "First lesson",
            StartsAt = Now.AddDays(1),
            EndsAt = Now.AddDays(1).AddHours(2)
        };

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status201Created,
            endpoint.HttpContext.Response.StatusCode);

        Assert.Equal(
            $"/api/courses/{courseId}/sessions/{session.Id}",
            endpoint.HttpContext.Response.Headers.Location.ToString());

        responseBody.Position = 0;

        var response =
            await JsonSerializer.DeserializeAsync<CreateCourseSessionResponse>(
                responseBody,
                new JsonSerializerOptions(JsonSerializerDefaults.Web),
                cancellationToken: CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(session.Id, response.Id);
        Assert.Equal(courseId, response.CourseId);
        Assert.Equal(session.Title, response.Title);
        Assert.Equal(session.Description, response.Description);
        Assert.Equal(session.StartsAt, response.StartsAt);
        Assert.Equal(session.EndsAt, response.EndsAt);
        Assert.Equal(CourseSessionStatus.Scheduled.ToString(), response.Status);
        Assert.Equal(Now, response.CreatedAt);
        Assert.Equal(Now, response.UpdatedAt);

        sender.Verify(
            x => x.Send(
                It.Is<CreateCourseSessionCommand>(
                    command =>
                        command.CourseId == courseId &&
                        command.Title == request.Title &&
                        command.Description == request.Description &&
                        command.StartsAt == request.StartsAt &&
                        command.EndsAt == request.EndsAt),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_UserIsForbidden_ReturnsForbidden()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<CreateCourseSessionCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                CreateCourseSessionResult.Failure(
                    CreateCourseSessionError.Forbidden));

        var endpoint = Factory.Create<CreateCourseSessionEndpoint>(
            sender.Object);

        // Act
        await endpoint.HandleAsync(
            new CreateCourseSessionRequest
            {
                CourseId = Guid.NewGuid()
            },
            CancellationToken.None);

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
                It.IsAny<CreateCourseSessionCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                CreateCourseSessionResult.Failure(
                    CreateCourseSessionError.CourseNotFound));

        var endpoint = Factory.Create<CreateCourseSessionEndpoint>(
            sender.Object);

        // Act
        await endpoint.HandleAsync(
            new CreateCourseSessionRequest
            {
                CourseId = Guid.NewGuid()
            },
            CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status404NotFound,
            endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Handle_CourseIsArchived_ReturnsConflictWithProblemDetails()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<CreateCourseSessionCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                CreateCourseSessionResult.Failure(
                    CreateCourseSessionError.CourseArchived));

        var endpoint = Factory.Create<CreateCourseSessionEndpoint>(
            sender.Object);

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        // Act
        await endpoint.HandleAsync(
            new CreateCourseSessionRequest
            {
                CourseId = Guid.NewGuid()
            },
            CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status409Conflict,
            endpoint.HttpContext.Response.StatusCode);

        Assert.StartsWith(
            "application/json",
            endpoint.HttpContext.Response.ContentType);

        responseBody.Position = 0;

        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            responseBody,
            new JsonSerializerOptions(JsonSerializerDefaults.Web),
            cancellationToken: CancellationToken.None);

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
        Assert.Equal("Course is archived.", problem.Title);
        Assert.Equal(
            "New sessions cannot be scheduled for archived courses.",
            problem.Detail);
    }

    [Fact]
    public async Task Handle_ScheduleOverlap_ReturnsConflictWithProblemDetails()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<CreateCourseSessionCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                CreateCourseSessionResult.Failure(
                    CreateCourseSessionError.ScheduleOverlap));

        var endpoint = Factory.Create<CreateCourseSessionEndpoint>(
            sender.Object);

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        // Act
        await endpoint.HandleAsync(
            new CreateCourseSessionRequest
            {
                CourseId = Guid.NewGuid()
            },
            CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status409Conflict,
            endpoint.HttpContext.Response.StatusCode);

        responseBody.Position = 0;

        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            responseBody,
            new JsonSerializerOptions(JsonSerializerDefaults.Web),
            cancellationToken: CancellationToken.None);

        Assert.NotNull(problem);
        Assert.Equal("Session overlaps another session.", problem.Title);
    }
}
