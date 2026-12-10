using System.Text.Json;
using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class ReassignCourseTeacherEndpointTests
{
    [Fact]
    public async Task HandleAsync_WhenReassignSucceeds_Returns200WithTheNewTeacher()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var course = Course.Create("Test Course", null, Guid.NewGuid(), now);
        var newTeacherId = Guid.NewGuid();
        course.ReassignTeacher(newTeacherId, now.AddMinutes(5));

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<ReassignCourseTeacherCommand>(command =>
                    command.Id == course.Id && command.TeacherId == newTeacherId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ReassignCourseTeacherResult.Success(course, "Ana Teacher"));

        var endpoint = Factory.Create<ReassignCourseTeacherEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(
            new ReassignCourseTeacherRequest { Id = course.Id, TeacherId = newTeacherId },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        Assert.NotNull(endpoint.Response);
        Assert.Equal(course.Id, endpoint.Response.Id);
        Assert.Equal(newTeacherId, endpoint.Response.TeacherId);
        Assert.Equal("Draft", endpoint.Response.Status);
        Assert.Equal(now.AddMinutes(5), endpoint.Response.UpdatedAt);
        Assert.Equal("Ana Teacher", endpoint.Response.TeacherDisplayName);
        Assert.True(endpoint.Response.TeacherIsActive);
    }

    [Theory]
    [InlineData(ReassignCourseTeacherError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ReassignCourseTeacherError.Forbidden, StatusCodes.Status403Forbidden)]
    public async Task HandleAsync_WhenReassignFails_ReturnsMatchingStatus(
        ReassignCourseTeacherError error,
        int expectedStatus)
    {
        // Arrange
        var endpoint = Factory.Create<ReassignCourseTeacherEndpoint>(SenderReturning(error));

        // Act
        await endpoint.HandleAsync(CreateRequest(), CancellationToken.None);

        // Assert
        Assert.Equal(expectedStatus, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(
        ReassignCourseTeacherError.InvalidTeacher,
        StatusCodes.Status400BadRequest,
        "The assigned teacher does not exist, is inactive, or does not have the Teacher role.")]
    [InlineData(
        ReassignCourseTeacherError.Archived,
        StatusCodes.Status409Conflict,
        "Archived courses cannot be modified.")]
    [InlineData(
        ReassignCourseTeacherError.SameTeacher,
        StatusCodes.Status400BadRequest,
        "The course already has this teacher.")]
    [InlineData(
        ReassignCourseTeacherError.SessionLive,
        StatusCodes.Status409Conflict,
        "Complete the live session before changing the teacher.")]
    public async Task HandleAsync_WhenRuleFails_ReturnsProblemDetails(
        ReassignCourseTeacherError error,
        int expectedStatus,
        string expectedDetail)
    {
        // Arrange
        var endpoint = Factory.Create<ReassignCourseTeacherEndpoint>(SenderReturning(error));

        using var body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;

        // Act
        await endpoint.HandleAsync(CreateRequest(), CancellationToken.None);

        // Assert
        Assert.Equal(expectedStatus, endpoint.HttpContext.Response.StatusCode);

        body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(body);

        Assert.NotNull(problem);
        Assert.Equal(expectedStatus, problem.Status);
        Assert.Equal("Course teacher cannot be changed.", problem.Title);
        Assert.Equal(expectedDetail, problem.Detail);
    }

    private static ReassignCourseTeacherRequest CreateRequest()
    {
        return new ReassignCourseTeacherRequest
        {
            Id = Guid.NewGuid(),
            TeacherId = Guid.NewGuid()
        };
    }

    private static ISender SenderReturning(ReassignCourseTeacherError error)
    {
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(It.IsAny<ReassignCourseTeacherCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ReassignCourseTeacherResult.Failure(error));

        return sender.Object;
    }
}
