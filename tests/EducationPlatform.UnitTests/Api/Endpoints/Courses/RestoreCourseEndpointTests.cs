using System.Text.Json;
using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.RestoreCourse;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class RestoreCourseEndpointTests
{
    [Fact]
    public async Task HandleAsync_WhenRestoreSucceeds_Returns200WithDraftCourse()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var course = Course.Create("Test Course", null, Guid.NewGuid(), now);
        course.Archive(now.AddMinutes(1));
        course.Restore(now.AddMinutes(2));

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<RestoreCourseCommand>(command => command.Id == course.Id),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RestoreCourseResult.Success(course));

        var endpoint = Factory.Create<RestoreCourseEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(
            new RestoreCourseRequest { Id = course.Id },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        Assert.NotNull(endpoint.Response);
        Assert.Equal(course.Id, endpoint.Response.Id);
        Assert.Equal("Draft", endpoint.Response.Status);
        Assert.Equal(course.UpdatedAt, endpoint.Response.UpdatedAt);
    }

    [Theory]
    [InlineData(RestoreCourseError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(RestoreCourseError.Forbidden, StatusCodes.Status403Forbidden)]
    public async Task HandleAsync_WhenRestoreFails_ReturnsMatchingStatus(
        RestoreCourseError error,
        int expectedStatus)
    {
        // Arrange
        var endpoint = Factory.Create<RestoreCourseEndpoint>(SenderReturning(error));

        // Act
        await endpoint.HandleAsync(
            new RestoreCourseRequest { Id = Guid.NewGuid() },
            CancellationToken.None);

        // Assert
        Assert.Equal(expectedStatus, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task HandleAsync_WhenCourseIsNotArchived_Returns409WithProblemDetails()
    {
        // Arrange
        var endpoint = Factory.Create<RestoreCourseEndpoint>(
            SenderReturning(RestoreCourseError.InvalidStatus));

        using var body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;

        // Act
        await endpoint.HandleAsync(
            new RestoreCourseRequest { Id = Guid.NewGuid() },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status409Conflict, endpoint.HttpContext.Response.StatusCode);

        body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(body);

        Assert.NotNull(problem);
        Assert.Equal("Course cannot be restored.", problem.Title);
        Assert.Equal("Only archived courses can be restored.", problem.Detail);
    }

    private static ISender SenderReturning(RestoreCourseError error)
    {
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(It.IsAny<RestoreCourseCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RestoreCourseResult.Failure(error));

        return sender.Object;
    }
}
