using System.Text.Json;
using EducationPlatform.Api.Endpoints.Enrollments;
using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.Enrollments;

public sealed class EnrollStudentEndpointTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_StudentSuccessfullyEnrolls_ReturnsCreated()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        var enrollment = Enrollment.Create(
            courseId,
            studentId,
            Now);

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<EnrollStudentCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(EnrollStudentResult.Success(enrollment));

        var endpoint = Factory.Create<EnrollStudentEndpoint>(
            sender.Object);

        var request = new EnrollStudentRequest
        {
            Id = courseId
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
            $"/api/courses/{courseId}/enrollments/me",
            endpoint.HttpContext.Response.Headers.Location.ToString());

        responseBody.Position = 0;

        var response = await JsonSerializer.DeserializeAsync<EnrollmentResponse>(
            responseBody,
            new JsonSerializerOptions(JsonSerializerDefaults.Web),
            cancellationToken: CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(enrollment.Id, response.Id);
        Assert.Equal(courseId, response.CourseId);
        Assert.Equal(studentId, response.StudentId);
        Assert.Equal(EnrollmentStatus.Active.ToString(), response.Status);
        Assert.Equal(Now, response.EnrolledAt);
        Assert.Null(response.WithdrawnAt);
        Assert.False(response.IsBlocked);

        sender.Verify(
            x => x.Send(
                It.Is<EnrollStudentCommand>(
                    command => command.CourseId == courseId),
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
                It.IsAny<EnrollStudentCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                EnrollStudentResult.Failure(EnrollStudentError.Forbidden));

        var endpoint = Factory.Create<EnrollStudentEndpoint>(
            sender.Object);

        // Act
        await endpoint.HandleAsync(
            new EnrollStudentRequest { Id = Guid.NewGuid() },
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
                It.IsAny<EnrollStudentCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                EnrollStudentResult.Failure(
                    EnrollStudentError.CourseNotFound));

        var endpoint = Factory.Create<EnrollStudentEndpoint>(
            sender.Object);

        // Act
        await endpoint.HandleAsync(
            new EnrollStudentRequest { Id = Guid.NewGuid() },
            CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status404NotFound,
            endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(
        EnrollStudentError.CourseNotAvailable,
        "Course is not available for enrollment.",
        "Only published courses can be enrolled in.")]
    [InlineData(
        EnrollStudentError.AlreadyEnrolled,
        "Already enrolled.",
        "You are already enrolled in this course.")]
    [InlineData(
        EnrollStudentError.RemovedByStaff,
        "You were removed from this course.",
        "Ask the course's teacher or an administrator to let you enroll again.")]
    public async Task Handle_ConflictOccurs_ReturnsConflictWithProblemDetails(
        EnrollStudentError error,
        string expectedTitle,
        string expectedDetail)
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<EnrollStudentCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(EnrollStudentResult.Failure(error));

        var endpoint = Factory.Create<EnrollStudentEndpoint>(
            sender.Object);

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        // Act
        await endpoint.HandleAsync(
            new EnrollStudentRequest { Id = Guid.NewGuid() },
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
        Assert.Equal(expectedTitle, problem.Title);
        Assert.Equal(expectedDetail, problem.Detail);
    }

    // Spec 008 contract "Changed endpoint (002)".
    [Theory]
    [InlineData(
        EnrollStudentError.InvitationNotValid,
        StatusCodes.Status409Conflict,
        "This invitation is no longer valid.")]
    [InlineData(
        EnrollStudentError.InvitationForAnotherUser,
        StatusCodes.Status403Forbidden,
        "This invitation is for another email address.")]
    public async Task Handle_InvitationFailure_ReturnsTheContractText(
        EnrollStudentError error,
        int expectedStatus,
        string expectedDetail)
    {
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<EnrollStudentCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(EnrollStudentResult.Failure(error));
        var endpoint = Factory.Create<EnrollStudentEndpoint>(sender.Object);
        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        await endpoint.HandleAsync(
            new EnrollStudentRequest { Id = Guid.NewGuid(), InvitationToken = "token" },
            CancellationToken.None);

        Assert.Equal(expectedStatus, endpoint.HttpContext.Response.StatusCode);
        responseBody.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            responseBody,
            new JsonSerializerOptions(JsonSerializerDefaults.Web),
            cancellationToken: CancellationToken.None);
        Assert.Equal(expectedDetail, problem!.Detail);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("abc", "abc")]
    public async Task Handle_PassesTheTokenOrNull(string? token, string? expected)
    {
        var courseId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<EnrollStudentCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(EnrollStudentResult.Success(Enrollment.Create(courseId, Guid.NewGuid(), Now)));
        var endpoint = Factory.Create<EnrollStudentEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();

        await endpoint.HandleAsync(
            new EnrollStudentRequest { Id = courseId, InvitationToken = token },
            CancellationToken.None);

        sender.Verify(
            x => x.Send(new EnrollStudentCommand(courseId, expected), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
