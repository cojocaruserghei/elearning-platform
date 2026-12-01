using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.PublishCourse;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class PublishCourseEndpointTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_PublishingDraftCourse_ReturnsOk()
    {
        // Arrange
        var course = Course.Create(
            "Test course",
            "Test description",
            Guid.NewGuid(),
            Now);

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<PublishCourseCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(PublishCourseResult.Success(course));

        var endpoint = Factory.Create<PublishCourseEndpoint>(
            sender.Object);

        var request = new PublishCourseRequest
        {
            Id = course.Id
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status200OK,
            endpoint.HttpContext.Response.StatusCode);

        Assert.NotNull(endpoint.Response);
        Assert.Equal(course.Id, endpoint.Response.Id);
        Assert.Equal(course.Title, endpoint.Response.Title);
        Assert.Equal(course.Description, endpoint.Response.Description);
        Assert.Equal(CourseStatus.Draft.ToString(), endpoint.Response.Status);

        sender.Verify(
            x => x.Send(
                It.Is<PublishCourseCommand>(
                    command => command.Id == course.Id),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_CourseDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<PublishCourseCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                PublishCourseResult.Failure(PublishCourseError.NotFound));

        var endpoint = Factory.Create<PublishCourseEndpoint>(
            sender.Object);

        var request = new PublishCourseRequest
        {
            Id = Guid.NewGuid()
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status404NotFound,
            endpoint.HttpContext.Response.StatusCode);

        sender.Verify(
            x => x.Send(
                It.Is<PublishCourseCommand>(
                    command => command.Id == request.Id),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_UserCannotPublishCourse_ReturnsForbidden()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<PublishCourseCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                PublishCourseResult.Failure(PublishCourseError.Forbidden));

        var endpoint = Factory.Create<PublishCourseEndpoint>(
            sender.Object);

        var request = new PublishCourseRequest
        {
            Id = Guid.NewGuid()
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status403Forbidden,
            endpoint.HttpContext.Response.StatusCode);

        sender.Verify(
            x => x.Send(
                It.Is<PublishCourseCommand>(
                    command => command.Id == request.Id),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenCourseCannotBePublished_Returns409ConflictWithProblemDetails()
    {
        // Arrange
        var courseId = Guid.NewGuid();

        var request = new PublishCourseRequest
        {
            Id = courseId
        };

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<PublishCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(PublishCourseResult.Failure(
                PublishCourseError.InvalidStatus));

        var endpoint = Factory.Create<PublishCourseEndpoint>(
            sender.Object);

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        // Act
        await endpoint.HandleAsync(
            request,
            CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status409Conflict,
            endpoint.HttpContext.Response.StatusCode);

        Assert.StartsWith(
            "application/json",
            endpoint.HttpContext.Response.ContentType);

        responseBody.Position = 0;

        var problem = await System.Text.Json.JsonSerializer
            .DeserializeAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(
                responseBody,
                cancellationToken: CancellationToken.None);

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
        Assert.Equal("Course cannot be published.", problem.Title);
        Assert.Equal(
            "Only draft courses can be published.",
            problem.Detail);

        sender.Verify(
            x => x.Send(
                It.Is<PublishCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
