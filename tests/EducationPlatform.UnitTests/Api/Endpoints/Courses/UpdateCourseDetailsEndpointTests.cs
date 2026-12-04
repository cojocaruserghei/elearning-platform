using System.Text.Json;
using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class UpdateCourseDetailsEndpointTests
{
    [Fact]
    public async Task HandleAsync_WhenUpdateSucceeds_Returns200WithTheSavedValues()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var course = Course.Create("Old title", null, Guid.NewGuid(), now);
        course.UpdateDetails("  New title  ", "  New description  ", now.AddMinutes(5));

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<UpdateCourseDetailsCommand>(command =>
                    command.Id == course.Id &&
                    command.Title == "  New title  " &&
                    command.Description == "  New description  "),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateCourseDetailsResult.Success(course));

        var endpoint = Factory.Create<UpdateCourseDetailsEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(
            new UpdateCourseDetailsRequest
            {
                Id = course.Id,
                Title = "  New title  ",
                Description = "  New description  "
            },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        Assert.NotNull(endpoint.Response);
        Assert.Equal(course.Id, endpoint.Response.Id);
        Assert.Equal("New title", endpoint.Response.Title);
        Assert.Equal("New description", endpoint.Response.Description);
        Assert.Equal(course.TeacherId, endpoint.Response.TeacherId);
        Assert.Equal("Draft", endpoint.Response.Status);
        Assert.Equal(now.AddMinutes(5), endpoint.Response.UpdatedAt);
    }

    [Theory]
    [InlineData(UpdateCourseDetailsError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(UpdateCourseDetailsError.Forbidden, StatusCodes.Status403Forbidden)]
    public async Task HandleAsync_WhenUpdateFails_ReturnsMatchingStatus(
        UpdateCourseDetailsError error,
        int expectedStatus)
    {
        // Arrange
        var endpoint = Factory.Create<UpdateCourseDetailsEndpoint>(SenderReturning(error));

        // Act
        await endpoint.HandleAsync(CreateRequest(), CancellationToken.None);

        // Assert
        Assert.Equal(expectedStatus, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task HandleAsync_WhenCourseIsArchived_Returns409WithProblemDetails()
    {
        // Arrange
        var endpoint = Factory.Create<UpdateCourseDetailsEndpoint>(
            SenderReturning(UpdateCourseDetailsError.Archived));

        using var body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;

        // Act
        await endpoint.HandleAsync(CreateRequest(), CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status409Conflict, endpoint.HttpContext.Response.StatusCode);

        body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(body);

        Assert.NotNull(problem);
        Assert.Equal("Course cannot be modified.", problem.Title);
        Assert.Equal("Archived courses cannot be modified.", problem.Detail);
    }

    private static UpdateCourseDetailsRequest CreateRequest()
    {
        return new UpdateCourseDetailsRequest
        {
            Id = Guid.NewGuid(),
            Title = "Title"
        };
    }

    private static ISender SenderReturning(UpdateCourseDetailsError error)
    {
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(It.IsAny<UpdateCourseDetailsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateCourseDetailsResult.Failure(error));

        return sender.Object;
    }
}
