
using System.Text.Json;
using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.UnpublishCourse;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class UnpublishCourseEndpointTests
{
    [Fact]
    public async Task HandleAsync_WhenUnpublishSucceeds_Returns200Ok()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var course = EducationPlatform.Domain.Entities.Course.Create(
            "Test Course",
            "Test Description",
            teacherId,
            now);

        course.Publish(now);
        course.Unpublish(now.AddMinutes(1));

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<UnpublishCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(UnpublishCourseResult.Success(course));

        var endpoint = Factory.Create<UnpublishCourseEndpoint>(
            sender.Object);

        var request = new PublishCourseRequest
        {
            Id = courseId
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK,
            endpoint.HttpContext.Response.StatusCode);

        var response = endpoint.Response;

        Assert.NotNull(response);
        Assert.Equal(course.Id, response.Id);
        Assert.Equal(course.Title, response.Title);
        Assert.Equal(course.Description, response.Description);
        Assert.Equal(course.TeacherId, response.TeacherId);
        Assert.Equal("Draft", response.Status);
        Assert.Equal(course.CreatedAt, response.CreatedAt);
        Assert.Equal(course.UpdatedAt, response.UpdatedAt);

        sender.Verify(
            x => x.Send(
                It.Is<UnpublishCourseCommand>(command => command.Id == courseId),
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
                It.Is<UnpublishCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(UnpublishCourseResult.Failure(
                UnpublishCourseError.NotFound));

        var endpoint = Factory.Create<UnpublishCourseEndpoint>(
            sender.Object);

        var request = new PublishCourseRequest
        {
            Id = courseId
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status404NotFound,
            endpoint.HttpContext.Response.StatusCode);

        sender.Verify(
            x => x.Send(
                It.Is<UnpublishCourseCommand>(command => command.Id == courseId),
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
                It.Is<UnpublishCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(UnpublishCourseResult.Failure(
                UnpublishCourseError.Forbidden));

        var endpoint = Factory.Create<UnpublishCourseEndpoint>(
            sender.Object);

        var request = new PublishCourseRequest
        {
            Id = courseId
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status403Forbidden,
            endpoint.HttpContext.Response.StatusCode);

        sender.Verify(
            x => x.Send(
                It.Is<UnpublishCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenCourseCannotBeUnpublished_Returns409ConflictWithProblemDetails()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<UnpublishCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(UnpublishCourseResult.Failure(
                UnpublishCourseError.InvalidStatus));

        var endpoint = Factory.Create<UnpublishCourseEndpoint>(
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
        Assert.Equal(StatusCodes.Status409Conflict,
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
        Assert.Equal("Course cannot be unpublished.", problem.Title);
        Assert.Equal(
            "Only published courses can be unpublished.",
            problem.Detail);

        sender.Verify(
            x => x.Send(
                It.Is<UnpublishCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
