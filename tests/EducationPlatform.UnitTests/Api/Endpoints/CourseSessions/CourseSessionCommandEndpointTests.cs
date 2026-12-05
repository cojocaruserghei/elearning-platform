using System.Text.Json;
using EducationPlatform.Api.Endpoints.CourseSessions;
using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CompleteCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.UpdateCourseSessionDetails;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.CourseSessions;

/// <summary>
/// 003 Gap 2: how the update, reschedule, start, complete and cancel endpoints map results to HTTP
/// (the archived and concurrent-change 409s are in <see cref="CourseSessionCommandEndpointConflictTests"/>).
/// </summary>
public sealed class CourseSessionCommandEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid sessionId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    // --- Update details ---

    [Fact]
    public async Task UpdateDetails_Success_Returns204AndSendsRouteAndBody()
    {
        Returns<UpdateCourseSessionDetailsCommand, UpdateCourseSessionDetailsResult>(UpdateCourseSessionDetailsResult.Success());
        var endpoint = CreateEndpoint<UpdateCourseSessionDetailsEndpoint>();

        await endpoint.HandleAsync(new UpdateCourseSessionDetailsRequest("Fractions", "Bring paper"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(x => x.Send(
            new UpdateCourseSessionDetailsCommand(courseId, sessionId, "Fractions", "Bring paper"),
            It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData(UpdateCourseSessionDetailsError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(UpdateCourseSessionDetailsError.CourseNotFound, StatusCodes.Status404NotFound)]
    [InlineData(UpdateCourseSessionDetailsError.SessionNotFound, StatusCodes.Status404NotFound)]
    [InlineData(UpdateCourseSessionDetailsError.SessionDoesNotBelongToCourse, StatusCodes.Status404NotFound)]
    public async Task UpdateDetails_Error_ReturnsStatus(UpdateCourseSessionDetailsError error, int status)
    {
        Returns<UpdateCourseSessionDetailsCommand, UpdateCourseSessionDetailsResult>(UpdateCourseSessionDetailsResult.Failure(error));
        var endpoint = CreateEndpoint<UpdateCourseSessionDetailsEndpoint>();

        await endpoint.HandleAsync(new UpdateCourseSessionDetailsRequest("Fractions", null), CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task UpdateDetails_NotScheduled_Returns409ProblemDetails()
    {
        Returns<UpdateCourseSessionDetailsCommand, UpdateCourseSessionDetailsResult>(
            UpdateCourseSessionDetailsResult.Failure(UpdateCourseSessionDetailsError.SessionCannotBeUpdated));
        var endpoint = CreateEndpoint<UpdateCourseSessionDetailsEndpoint>();

        await endpoint.HandleAsync(new UpdateCourseSessionDetailsRequest("Fractions", null), CancellationToken.None);

        await AssertConflictAsync(endpoint.HttpContext, "Session cannot be edited.");
    }

    // --- Reschedule ---

    [Fact]
    public async Task Reschedule_Success_Returns204AndSendsReason()
    {
        Returns<RescheduleCourseSessionCommand, RescheduleCourseSessionResult>(RescheduleCourseSessionResult.Success());
        var endpoint = CreateEndpoint<RescheduleCourseSessionEndpoint>();
        var request = new RescheduleCourseSessionRequest(Now.AddDays(1), Now.AddDays(1).AddHours(1), "Room change");

        await endpoint.HandleAsync(request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(x => x.Send(
            new RescheduleCourseSessionCommand(courseId, sessionId, request.StartsAt, request.EndsAt, "Room change"),
            It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData(RescheduleCourseSessionError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(RescheduleCourseSessionError.CourseNotFound, StatusCodes.Status404NotFound)]
    [InlineData(RescheduleCourseSessionError.SessionNotFound, StatusCodes.Status404NotFound)]
    [InlineData(RescheduleCourseSessionError.SessionDoesNotBelongToCourse, StatusCodes.Status404NotFound)]
    public async Task Reschedule_Error_ReturnsStatus(RescheduleCourseSessionError error, int status)
    {
        Returns<RescheduleCourseSessionCommand, RescheduleCourseSessionResult>(RescheduleCourseSessionResult.Failure(error));
        var endpoint = CreateEndpoint<RescheduleCourseSessionEndpoint>();

        await endpoint.HandleAsync(new RescheduleCourseSessionRequest(Now, Now.AddHours(1), "Room change"), CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(RescheduleCourseSessionError.SessionCannotBeRescheduled, "Session cannot be rescheduled.")]
    [InlineData(RescheduleCourseSessionError.ScheduleOverlap, "Session overlaps another session.")]
    public async Task Reschedule_Conflict_Returns409ProblemDetails(RescheduleCourseSessionError error, string title)
    {
        Returns<RescheduleCourseSessionCommand, RescheduleCourseSessionResult>(RescheduleCourseSessionResult.Failure(error));
        var endpoint = CreateEndpoint<RescheduleCourseSessionEndpoint>();

        await endpoint.HandleAsync(new RescheduleCourseSessionRequest(Now, Now.AddHours(1), "Room change"), CancellationToken.None);

        await AssertConflictAsync(endpoint.HttpContext, title);
    }

    // --- Start ---

    [Fact]
    public async Task Start_Success_Returns204()
    {
        Returns<StartCourseSessionCommand, StartCourseSessionResult>(StartCourseSessionResult.Success());
        var endpoint = CreateEndpoint<StartCourseSessionEndpoint>();

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(x => x.Send(new StartCourseSessionCommand(courseId, sessionId), It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData(StartCourseSessionError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(StartCourseSessionError.CourseNotFound, StatusCodes.Status404NotFound)]
    [InlineData(StartCourseSessionError.SessionNotFound, StatusCodes.Status404NotFound)]
    [InlineData(StartCourseSessionError.SessionDoesNotBelongToCourse, StatusCodes.Status404NotFound)]
    public async Task Start_Error_ReturnsStatus(StartCourseSessionError error, int status)
    {
        Returns<StartCourseSessionCommand, StartCourseSessionResult>(StartCourseSessionResult.Failure(error));
        var endpoint = CreateEndpoint<StartCourseSessionEndpoint>();

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(StartCourseSessionError.SessionCannotBeStarted, "Session cannot be started.")]
    [InlineData(StartCourseSessionError.OutsideStartWindow, "Session is outside its start window.")]
    public async Task Start_Conflict_Returns409ProblemDetails(StartCourseSessionError error, string title)
    {
        Returns<StartCourseSessionCommand, StartCourseSessionResult>(StartCourseSessionResult.Failure(error));
        var endpoint = CreateEndpoint<StartCourseSessionEndpoint>();

        await endpoint.HandleAsync(CancellationToken.None);

        await AssertConflictAsync(endpoint.HttpContext, title);
    }

    // --- Complete ---

    [Fact]
    public async Task Complete_Success_Returns204()
    {
        // The ClassroomClosed broadcast is the handler's job now (003 Gap 9); see CompleteCourseSessionCommandHandlerTests.
        Returns<CompleteCourseSessionCommand, CompleteCourseSessionResult>(CompleteCourseSessionResult.Success());
        var endpoint = CreateEndpoint<CompleteCourseSessionEndpoint>();

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(x => x.Send(new CompleteCourseSessionCommand(courseId, sessionId), It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData(CompleteCourseSessionError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(CompleteCourseSessionError.CourseNotFound, StatusCodes.Status404NotFound)]
    [InlineData(CompleteCourseSessionError.SessionNotFound, StatusCodes.Status404NotFound)]
    [InlineData(CompleteCourseSessionError.SessionDoesNotBelongToCourse, StatusCodes.Status404NotFound)]
    public async Task Complete_Error_ReturnsStatus(CompleteCourseSessionError error, int status)
    {
        Returns<CompleteCourseSessionCommand, CompleteCourseSessionResult>(CompleteCourseSessionResult.Failure(error));
        var endpoint = CreateEndpoint<CompleteCourseSessionEndpoint>();

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Complete_NotLive_Returns409ProblemDetails()
    {
        Returns<CompleteCourseSessionCommand, CompleteCourseSessionResult>(
            CompleteCourseSessionResult.Failure(CompleteCourseSessionError.SessionCannotBeCompleted));
        var endpoint = CreateEndpoint<CompleteCourseSessionEndpoint>();

        await endpoint.HandleAsync(CancellationToken.None);

        await AssertConflictAsync(endpoint.HttpContext, "Session cannot be completed.");
    }

    // --- Cancel ---

    [Fact]
    public async Task Cancel_Success_Returns204AndSendsReason()
    {
        Returns<CancelCourseSessionCommand, CancelCourseSessionResult>(CancelCourseSessionResult.Success());
        var endpoint = CreateEndpoint<CancelCourseSessionEndpoint>();

        await endpoint.HandleAsync(new CancelCourseSessionRequest("Teacher is ill"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(x => x.Send(
            new CancelCourseSessionCommand(courseId, sessionId, "Teacher is ill"),
            It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData(CancelCourseSessionError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(CancelCourseSessionError.CourseNotFound, StatusCodes.Status404NotFound)]
    [InlineData(CancelCourseSessionError.SessionNotFound, StatusCodes.Status404NotFound)]
    [InlineData(CancelCourseSessionError.SessionDoesNotBelongToCourse, StatusCodes.Status404NotFound)]
    public async Task Cancel_Error_ReturnsStatus(CancelCourseSessionError error, int status)
    {
        Returns<CancelCourseSessionCommand, CancelCourseSessionResult>(CancelCourseSessionResult.Failure(error));
        var endpoint = CreateEndpoint<CancelCourseSessionEndpoint>();

        await endpoint.HandleAsync(new CancelCourseSessionRequest("Teacher is ill"), CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Cancel_NotScheduled_Returns409ProblemDetails()
    {
        Returns<CancelCourseSessionCommand, CancelCourseSessionResult>(
            CancelCourseSessionResult.Failure(CancelCourseSessionError.SessionCannotBeCancelled));
        var endpoint = CreateEndpoint<CancelCourseSessionEndpoint>();

        await endpoint.HandleAsync(new CancelCourseSessionRequest("Teacher is ill"), CancellationToken.None);

        await AssertConflictAsync(endpoint.HttpContext, "Session cannot be cancelled.");
    }

    private void Returns<TCommand, TResult>(TResult result)
        where TCommand : IRequest<TResult> =>
        sender
            .Setup(x => x.Send(It.IsAny<TCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    private TEndpoint CreateEndpoint<TEndpoint>()
        where TEndpoint : class, IEndpoint
    {
        var endpoint = Factory.Create<TEndpoint>(sender.Object);
        endpoint.HttpContext.Request.RouteValues["CourseId"] = courseId;
        endpoint.HttpContext.Request.RouteValues["SessionId"] = sessionId;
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
