using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

public sealed class RescheduleCourseSessionEndpoint(ISender sender)
    : Endpoint<RescheduleCourseSessionRequest>
{
    public override void Configure()
    {
        Put("/api/courses/{CourseId:guid}/sessions/{SessionId:guid}/schedule");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(
        RescheduleCourseSessionRequest req,
        CancellationToken ct)
    {
        var courseId = Route<Guid>("CourseId");
        var sessionId = Route<Guid>("SessionId");

        var command = new RescheduleCourseSessionCommand(
            courseId,
            sessionId,
            req.StartsAt,
            req.EndsAt,
            req.Reason);

        var result = await sender.Send(command, ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case RescheduleCourseSessionError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case RescheduleCourseSessionError.CourseNotFound:
                case RescheduleCourseSessionError.SessionNotFound:
                case RescheduleCourseSessionError.SessionDoesNotBelongToCourse:
                    await Send.NotFoundAsync(ct);
                    return;

                case RescheduleCourseSessionError.SessionCannotBeRescheduled:
                    await CourseSessionConflicts.SendInvalidStatusAsync(
                        HttpContext,
                        "Session cannot be rescheduled.",
                        "Only scheduled sessions can be rescheduled.",
                        ct);
                    return;

                case RescheduleCourseSessionError.CourseArchived:
                    await CourseSessionConflicts.SendCourseArchivedAsync(HttpContext, ct);
                    return;

                case RescheduleCourseSessionError.ConcurrentChange:
                    await CourseSessionConflicts.SendConcurrentChangeAsync(HttpContext, ct);
                    return;

                case RescheduleCourseSessionError.ScheduleOverlap:
                    await CourseSessionConflicts.SendScheduleOverlapAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected reschedule course session error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}
