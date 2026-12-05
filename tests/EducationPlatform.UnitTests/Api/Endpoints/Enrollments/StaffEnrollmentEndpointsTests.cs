using System.Text.Json;
using EducationPlatform.Api.Endpoints.Enrollments;
using EducationPlatform.Application.Enrollments.UseCases.Commands.LiftEnrollmentBlock;
using EducationPlatform.Application.Enrollments.UseCases.Commands.RemoveStudentFromCourse;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.Enrollments;

/// <summary>Remove a student and lift a removal block (FR-006b, FR-006c).</summary>
public sealed class StaffEnrollmentEndpointsTests
{
    [Fact]
    public async Task Remove_Succeeds_Returns204AndSendsRouteIds()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<RemoveStudentFromCourseCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RemoveStudentFromCourseResult.Success());
        var endpoint = CreateEndpoint<RemoveStudentFromCourseEndpoint>(sender.Object, courseId, studentId);

        // Act
        await endpoint.HandleAsync(CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(
            x => x.Send(
                It.Is<RemoveStudentFromCourseCommand>(c => c.CourseId == courseId && c.StudentId == studentId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(RemoveStudentFromCourseError.Forbidden, StatusCodes.Status403Forbidden, null)]
    [InlineData(RemoveStudentFromCourseError.CourseNotFound, StatusCodes.Status404NotFound, null)]
    [InlineData(RemoveStudentFromCourseError.EnrollmentNotFound, StatusCodes.Status404NotFound, null)]
    [InlineData(RemoveStudentFromCourseError.AlreadyWithdrawn, StatusCodes.Status409Conflict, "Enrollment already withdrawn.")]
    [InlineData(RemoveStudentFromCourseError.CourseArchived, StatusCodes.Status409Conflict, "Course is archived.")]
    public async Task Remove_Error_MapsToStatus(
        RemoveStudentFromCourseError error,
        int expectedStatus,
        string? expectedTitle)
    {
        // Arrange
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<RemoveStudentFromCourseCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RemoveStudentFromCourseResult.Failure(error));
        var endpoint = CreateEndpoint<RemoveStudentFromCourseEndpoint>(sender.Object, Guid.NewGuid(), Guid.NewGuid());

        // Act
        await endpoint.HandleAsync(CancellationToken.None);

        // Assert
        await AssertStatusAsync(endpoint.HttpContext, expectedStatus, expectedTitle);
    }

    [Fact]
    public async Task LiftBlock_Succeeds_Returns204()
    {
        // Arrange
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<LiftEnrollmentBlockCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(LiftEnrollmentBlockResult.Success());
        var endpoint = CreateEndpoint<LiftEnrollmentBlockEndpoint>(sender.Object, Guid.NewGuid(), Guid.NewGuid());

        // Act
        await endpoint.HandleAsync(CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(LiftEnrollmentBlockError.Forbidden, StatusCodes.Status403Forbidden, null)]
    [InlineData(LiftEnrollmentBlockError.CourseNotFound, StatusCodes.Status404NotFound, null)]
    [InlineData(LiftEnrollmentBlockError.EnrollmentNotFound, StatusCodes.Status404NotFound, null)]
    [InlineData(LiftEnrollmentBlockError.NotBlocked, StatusCodes.Status409Conflict, "Student is not blocked.")]
    public async Task LiftBlock_Error_MapsToStatus(
        LiftEnrollmentBlockError error,
        int expectedStatus,
        string? expectedTitle)
    {
        // Arrange
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<LiftEnrollmentBlockCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(LiftEnrollmentBlockResult.Failure(error));
        var endpoint = CreateEndpoint<LiftEnrollmentBlockEndpoint>(sender.Object, Guid.NewGuid(), Guid.NewGuid());

        // Act
        await endpoint.HandleAsync(CancellationToken.None);

        // Assert
        await AssertStatusAsync(endpoint.HttpContext, expectedStatus, expectedTitle);
    }

    private static TEndpoint CreateEndpoint<TEndpoint>(ISender sender, Guid courseId, Guid studentId)
        where TEndpoint : class, IEndpoint
    {
        var endpoint = Factory.Create<TEndpoint>(sender);
        endpoint.HttpContext.Request.RouteValues["id"] = courseId;
        endpoint.HttpContext.Request.RouteValues["studentId"] = studentId;
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    private static async Task AssertStatusAsync(HttpContext httpContext, int expectedStatus, string? expectedTitle)
    {
        Assert.Equal(expectedStatus, httpContext.Response.StatusCode);

        if (expectedTitle is null)
        {
            return;
        }

        httpContext.Response.Body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            httpContext.Response.Body,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.NotNull(problem);
        Assert.Equal(expectedStatus, problem.Status);
        Assert.Equal(expectedTitle, problem.Title);
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
    }
}
