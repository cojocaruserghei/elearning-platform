using EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

public sealed class CancelCourseSessionEndpoint(ISender sender)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/courses/{CourseId:guid}/sessions/{SessionId:guid}");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var courseId = Route<Guid>("CourseId");
        var sessionId = Route<Guid>("SessionId");

        var command = new CancelCourseSessionCommand(
            courseId,
            sessionId);

        var result = await sender.Send(command, ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case CancelCourseSessionError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case CancelCourseSessionError.CourseNotFound:
                case CancelCourseSessionError.SessionNotFound:
                case CancelCourseSessionError.SessionDoesNotBelongToCourse:
                    await Send.NotFoundAsync(ct);
                    return;

                case CancelCourseSessionError.SessionCannotBeCancelled:
                    await Send.ErrorsAsync(409, ct);
                    return;

                case CancelCourseSessionError.CourseArchived:
                    await CourseSessionConflicts.SendCourseArchivedAsync(HttpContext, ct);
                    return;

                case CancelCourseSessionError.ConcurrentChange:
                    await CourseSessionConflicts.SendConcurrentChangeAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected cancel course session error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}
