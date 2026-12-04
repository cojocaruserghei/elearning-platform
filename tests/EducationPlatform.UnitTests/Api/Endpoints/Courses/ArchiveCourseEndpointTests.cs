
using System.Text.Json;
using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class ArchiveCourseEndpointTests
{
    [Fact]
    public async Task HandleAsync_WhenArchiveSucceeds_Returns200Ok()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var course = Course.Create(
            "Test Course",
            "Test Description",
            teacherId,
            now);

        course.Archive(now.AddMinutes(1));

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<ArchiveCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArchiveCourseResult.Success(course));

        var endpoint = Factory.Create<ArchiveCourseEndpoint>(
            sender.Object);

        var request = new PublishCourseRequest
        {
            Id = courseId
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status200OK,
            endpoint.HttpContext.Response.StatusCode);

        var response = endpoint.Response;

        Assert.NotNull(response);
        Assert.Equal(course.Id, response.Id);
        Assert.Equal(course.Title, response.Title);
        Assert.Equal(course.Description, response.Description);
        Assert.Equal(course.TeacherId, response.TeacherId);
        Assert.Equal("Archived", response.Status);
        Assert.Equal(course.CreatedAt, response.CreatedAt);
        Assert.Equal(course.UpdatedAt, response.UpdatedAt);

        sender.Verify(
            x => x.Send(
                It.Is<ArchiveCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenCourseDoesNotExist_Returns404NotFound()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<ArchiveCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArchiveCourseResult.Failure(
                ArchiveCourseError.NotFound));

        var endpoint = Factory.Create<ArchiveCourseEndpoint>(
            sender.Object);

        var request = new PublishCourseRequest
        {
            Id = courseId
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status404NotFound,
            endpoint.HttpContext.Response.StatusCode);

        sender.Verify(
            x => x.Send(
                It.Is<ArchiveCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsForbidden_Returns403Forbidden()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<ArchiveCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArchiveCourseResult.Failure(
                ArchiveCourseError.Forbidden));

        var endpoint = Factory.Create<ArchiveCourseEndpoint>(
            sender.Object);

        var request = new PublishCourseRequest
        {
            Id = courseId
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status403Forbidden,
            endpoint.HttpContext.Response.StatusCode);

        sender.Verify(
            x => x.Send(
                It.Is<ArchiveCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(
        ArchiveCourseError.SessionLive,
        "Complete the live session before archiving the course.")]
    [InlineData(
        ArchiveCourseError.ConcurrentChange,
        "The course's sessions changed while it was being archived. Try again.")]
    public async Task HandleAsync_WhenSessionsBlockArchiving_Returns409ConflictWithProblemDetails(
        ArchiveCourseError error,
        string expectedDetail)
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<ArchiveCourseCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArchiveCourseResult.Failure(error));

        var endpoint = Factory.Create<ArchiveCourseEndpoint>(
            sender.Object);

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        // Act
        await endpoint.HandleAsync(
            new PublishCourseRequest { Id = Guid.NewGuid() },
            CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status409Conflict,
            endpoint.HttpContext.Response.StatusCode);

        responseBody.Position = 0;

        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            responseBody,
            cancellationToken: CancellationToken.None);

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
        Assert.Equal("Course cannot be archived.", problem.Title);
        Assert.Equal(expectedDetail, problem.Detail);
    }

    [Fact]
    public async Task HandleAsync_WhenCourseIsAlreadyArchived_Returns409ConflictWithProblemDetails()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<ArchiveCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArchiveCourseResult.Failure(
                ArchiveCourseError.InvalidStatus));

        var endpoint = Factory.Create<ArchiveCourseEndpoint>(
            sender.Object);

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        var request = new PublishCourseRequest
        {
            Id = courseId
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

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
            cancellationToken: CancellationToken.None);

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
        Assert.Equal("Course cannot be archived.", problem.Title);
        Assert.Equal("The course is already archived.", problem.Detail);

        sender.Verify(
            x => x.Send(
                It.Is<ArchiveCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
