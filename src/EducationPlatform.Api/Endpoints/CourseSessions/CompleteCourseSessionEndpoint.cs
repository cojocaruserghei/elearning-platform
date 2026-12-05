using EducationPlatform.Application.CourseSessions.UseCases.Commands.CompleteCourseSession;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

public sealed class CompleteCourseSessionEndpoint(ISender sender)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/courses/{CourseId:guid}/sessions/{SessionId:guid}/complete");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var courseId = Route<Guid>("CourseId");
        var sessionId = Route<Guid>("SessionId");

        var command = new CompleteCourseSessionCommand(
            courseId,
            sessionId);

        var result = await sender.Send(command, ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case CompleteCourseSessionError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case CompleteCourseSessionError.CourseNotFound:
                case CompleteCourseSessionError.SessionNotFound:
                case CompleteCourseSessionError.SessionDoesNotBelongToCourse:
                    await Send.NotFoundAsync(ct);
                    return;

                case CompleteCourseSessionError.SessionCannotBeCompleted:
                    await CourseSessionConflicts.SendInvalidStatusAsync(
                        HttpContext,
                        "Session cannot be completed.",
                        "Only live sessions can be completed.",
                        ct);
                    return;

                case CompleteCourseSessionError.CourseArchived:
                    await CourseSessionConflicts.SendCourseArchivedAsync(HttpContext, ct);
                    return;

                case CompleteCourseSessionError.ConcurrentChange:
                    await CourseSessionConflicts.SendConcurrentChangeAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected complete course session error: {result.Error}");
            }
        }

        // The handler has already sent ClassroomClosed to the classroom's clients (003 FR-007).
        await Send.NoContentAsync(ct);
    }
}
