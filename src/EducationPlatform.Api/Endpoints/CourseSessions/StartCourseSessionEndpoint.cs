using EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

public sealed class StartCourseSessionEndpoint(ISender sender)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/courses/{CourseId:guid}/sessions/{SessionId:guid}/start");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var courseId = Route<Guid>("CourseId");
        var sessionId = Route<Guid>("SessionId");

        var command = new StartCourseSessionCommand(
            courseId,
            sessionId);

        var result = await sender.Send(command, ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case StartCourseSessionError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case StartCourseSessionError.CourseNotFound:
                case StartCourseSessionError.SessionNotFound:
                case StartCourseSessionError.SessionDoesNotBelongToCourse:
                    await Send.NotFoundAsync(ct);
                    return;

                case StartCourseSessionError.SessionCannotBeStarted:
                    await CourseSessionConflicts.SendInvalidStatusAsync(
                        HttpContext,
                        "Session cannot be started.",
                        "Only scheduled sessions can be started.",
                        ct);
                    return;

                case StartCourseSessionError.CourseArchived:
                    await CourseSessionConflicts.SendCourseArchivedAsync(HttpContext, ct);
                    return;

                case StartCourseSessionError.ConcurrentChange:
                    await CourseSessionConflicts.SendConcurrentChangeAsync(HttpContext, ct);
                    return;

                case StartCourseSessionError.OutsideStartWindow:
                    await CourseSessionConflicts.SendOutsideStartWindowAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected start course session error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}
