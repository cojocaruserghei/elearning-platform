using System.Text.Json;
using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.DeleteCourse;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class DeleteCourseEndpointTests
{
    [Fact]
    public async Task HandleAsync_WhenDeleteSucceeds_Returns204()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<DeleteCourseCommand>(command => command.Id == courseId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteCourseResult.Success());

        var endpoint = Factory.Create<DeleteCourseEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(
            new DeleteCourseRequest { Id = courseId },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(DeleteCourseError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(DeleteCourseError.Forbidden, StatusCodes.Status403Forbidden)]
    public async Task HandleAsync_WhenDeleteFails_ReturnsMatchingStatus(
        DeleteCourseError error,
        int expectedStatus)
    {
        // Arrange
        var endpoint = Factory.Create<DeleteCourseEndpoint>(SenderReturning(error));

        // Act
        await endpoint.HandleAsync(
            new DeleteCourseRequest { Id = Guid.NewGuid() },
            CancellationToken.None);

        // Assert
        Assert.Equal(expectedStatus, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(DeleteCourseError.HasContent, "Course has content; archive it instead.")]
    [InlineData(DeleteCourseError.InvalidStatus, "Only draft courses can be deleted.")]
    public async Task HandleAsync_WhenCourseCannotBeDeleted_Returns409WithProblemDetails(
        DeleteCourseError error,
        string expectedDetail)
    {
        // Arrange
        var endpoint = Factory.Create<DeleteCourseEndpoint>(SenderReturning(error));

        using var body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;

        // Act
        await endpoint.HandleAsync(
            new DeleteCourseRequest { Id = Guid.NewGuid() },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status409Conflict, endpoint.HttpContext.Response.StatusCode);

        body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(body);

        Assert.NotNull(problem);
        Assert.Equal("Course cannot be deleted.", problem.Title);
        Assert.Equal(expectedDetail, problem.Detail);
    }

    private static ISender SenderReturning(DeleteCourseError error)
    {
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(It.IsAny<DeleteCourseCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteCourseResult.Failure(error));

        return sender.Object;
    }
}
