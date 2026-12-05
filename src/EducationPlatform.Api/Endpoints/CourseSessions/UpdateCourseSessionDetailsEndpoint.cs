using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.UpdateCourseSessionDetails;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

public sealed class UpdateCourseSessionDetailsEndpoint(ISender sender)
    : Endpoint<UpdateCourseSessionDetailsRequest>
{
    public override void Configure()
    {
        Put("/api/courses/{CourseId:guid}/sessions/{SessionId:guid}");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(
        UpdateCourseSessionDetailsRequest req,
        CancellationToken ct)
    {
        var courseId = Route<Guid>("CourseId");
        var sessionId = Route<Guid>("SessionId");

        var command = new UpdateCourseSessionDetailsCommand(
            courseId,
            sessionId,
            req.Title,
            req.Description);

        var result = await sender.Send(command, ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case UpdateCourseSessionDetailsError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case UpdateCourseSessionDetailsError.CourseNotFound:
                case UpdateCourseSessionDetailsError.SessionNotFound:
                case UpdateCourseSessionDetailsError.SessionDoesNotBelongToCourse:
                    await Send.NotFoundAsync(ct);
                    return;

                case UpdateCourseSessionDetailsError.SessionCannotBeUpdated:
                    await CourseSessionConflicts.SendInvalidStatusAsync(
                        HttpContext,
                        "Session cannot be edited.",
                        "Only scheduled sessions can be edited.",
                        ct);
                    return;

                case UpdateCourseSessionDetailsError.CourseArchived:
                    await CourseSessionConflicts.SendCourseArchivedAsync(HttpContext, ct);
                    return;

                case UpdateCourseSessionDetailsError.ConcurrentChange:
                    await CourseSessionConflicts.SendConcurrentChangeAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected update course session error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}
