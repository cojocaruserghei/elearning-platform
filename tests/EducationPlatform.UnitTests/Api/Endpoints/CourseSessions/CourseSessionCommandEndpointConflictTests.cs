using System.Text.Json;
using EducationPlatform.Api.Endpoints.CourseSessions;
using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Api.Hubs;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CompleteCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.UpdateCourseSessionDetails;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.CourseSessions;

/// <summary>
/// The archived-course and lost-race errors of the session commands answer 409 with a ProblemDetails body.
/// </summary>
public sealed class CourseSessionCommandEndpointConflictTests
{
    private const string ArchivedTitle = "Course is archived.";
    private const string ConcurrentChangeTitle = "Session was changed by another request.";

    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<ISender> sender = new();

    [Theory]
    [InlineData(UpdateCourseSessionDetailsError.CourseArchived, ArchivedTitle)]
    [InlineData(UpdateCourseSessionDetailsError.ConcurrentChange, ConcurrentChangeTitle)]
    public async Task UpdateDetails_ConflictError_Returns409ProblemDetails(
        UpdateCourseSessionDetailsError error,
        string expectedTitle)
    {
        // Arrange
        sender
            .Setup(x => x.Send(It.IsAny<UpdateCourseSessionDetailsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateCourseSessionDetailsResult.Failure(error));
        var endpoint = CreateEndpoint<UpdateCourseSessionDetailsEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(
            new UpdateCourseSessionDetailsRequest("New title", null),
            CancellationToken.None);

        // Assert
        await AssertConflictAsync(endpoint.HttpContext, expectedTitle);
    }

    [Theory]
    [InlineData(RescheduleCourseSessionError.CourseArchived, ArchivedTitle)]
    [InlineData(RescheduleCourseSessionError.ConcurrentChange, ConcurrentChangeTitle)]
    public async Task Reschedule_ConflictError_Returns409ProblemDetails(
        RescheduleCourseSessionError error,
        string expectedTitle)
    {
        // Arrange
        sender
            .Setup(x => x.Send(It.IsAny<RescheduleCourseSessionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RescheduleCourseSessionResult.Failure(error));
        var endpoint = CreateEndpoint<RescheduleCourseSessionEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(
            new RescheduleCourseSessionRequest(Now.AddDays(1), Now.AddDays(1).AddHours(1)),
            CancellationToken.None);

        // Assert
        await AssertConflictAsync(endpoint.HttpContext, expectedTitle);
    }

    [Theory]
    [InlineData(StartCourseSessionError.CourseArchived, ArchivedTitle)]
    [InlineData(StartCourseSessionError.ConcurrentChange, ConcurrentChangeTitle)]
    public async Task Start_ConflictError_Returns409ProblemDetails(
        StartCourseSessionError error,
        string expectedTitle)
    {
        // Arrange
        sender
            .Setup(x => x.Send(It.IsAny<StartCourseSessionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(StartCourseSessionResult.Failure(error));
        var endpoint = CreateEndpoint<StartCourseSessionEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(CancellationToken.None);

        // Assert
        await AssertConflictAsync(endpoint.HttpContext, expectedTitle);
    }

    [Theory]
    [InlineData(CompleteCourseSessionError.CourseArchived, ArchivedTitle)]
    [InlineData(CompleteCourseSessionError.ConcurrentChange, ConcurrentChangeTitle)]
    public async Task Complete_ConflictError_Returns409ProblemDetailsAndNotifiesNoOne(
        CompleteCourseSessionError error,
        string expectedTitle)
    {
        // Arrange
        sender
            .Setup(x => x.Send(It.IsAny<CompleteCourseSessionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CompleteCourseSessionResult.Failure(error));
        var classroomRepository = new Mock<ILiveClassroomRepository>();
        var hubContext = new Mock<IHubContext<ClassroomHub>>();
        var endpoint = CreateEndpoint<CompleteCourseSessionEndpoint>(
            sender.Object,
            classroomRepository.Object,
            hubContext.Object);

        // Act
        await endpoint.HandleAsync(CancellationToken.None);

        // Assert
        await AssertConflictAsync(endpoint.HttpContext, expectedTitle);
        classroomRepository.VerifyNoOtherCalls();
        hubContext.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(CancelCourseSessionError.CourseArchived, ArchivedTitle)]
    [InlineData(CancelCourseSessionError.ConcurrentChange, ConcurrentChangeTitle)]
    public async Task Cancel_ConflictError_Returns409ProblemDetails(
        CancelCourseSessionError error,
        string expectedTitle)
    {
        // Arrange
        sender
            .Setup(x => x.Send(It.IsAny<CancelCourseSessionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CancelCourseSessionResult.Failure(error));
        var endpoint = CreateEndpoint<CancelCourseSessionEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(CancellationToken.None);

        // Assert
        await AssertConflictAsync(endpoint.HttpContext, expectedTitle);
    }

    private static TEndpoint CreateEndpoint<TEndpoint>(params object[] dependencies)
        where TEndpoint : class, IEndpoint
    {
        var endpoint = Factory.Create<TEndpoint>(dependencies);
        endpoint.HttpContext.Request.RouteValues["CourseId"] = Guid.NewGuid();
        endpoint.HttpContext.Request.RouteValues["SessionId"] = Guid.NewGuid();
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    private static async Task AssertConflictAsync(HttpContext httpContext, string expectedTitle)
    {
        Assert.Equal(StatusCodes.Status409Conflict, httpContext.Response.StatusCode);

        httpContext.Response.Body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            httpContext.Response.Body,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
        Assert.Equal(expectedTitle, problem.Title);
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
    }
}
