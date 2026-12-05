using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CreateCourseSession;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

public sealed class CreateCourseSessionEndpoint(ISender sender)
    : Endpoint<CreateCourseSessionRequest, CreateCourseSessionResponse>
{
    public override void Configure()
    {
        Post("/api/courses/{CourseId:guid}/sessions");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(
        CreateCourseSessionRequest request,
        CancellationToken ct)
    {
        var command = new CreateCourseSessionCommand(
            request.CourseId,
            request.Title,
            request.Description,
            request.StartsAt,
            request.EndsAt);

        var result = await sender.Send(command, ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case CreateCourseSessionError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case CreateCourseSessionError.CourseNotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case CreateCourseSessionError.CourseArchived:
                    HttpContext.Response.StatusCode =
                        StatusCodes.Status409Conflict;

                    await HttpContext.Response.WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = StatusCodes.Status409Conflict,
                            Title = "Course is archived.",
                            Detail = "New sessions cannot be scheduled for archived courses."
                        },
                        ct);
                    return;

                case CreateCourseSessionError.ScheduleOverlap:
                    await CourseSessionConflicts.SendScheduleOverlapAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected course session error: {result.Error}");
            }
        }

        var session = result.Session!;

        var response = new CreateCourseSessionResponse(
            session.Id,
            session.CourseId,
            session.Title,
            session.Description,
            session.StartsAt,
            session.EndsAt,
            session.Status.ToString(),
            session.CreatedAt,
            session.UpdatedAt);

        // 003 Gap 10. Sessions have no single-session GET; the Location is the URL that edits and
        // cancels this session.
        HttpContext.Response.Headers.Location = PathFor(session.CourseId, session.Id);

        await Send.ResponseAsync(response, StatusCodes.Status201Created, ct);
    }

    public static string PathFor(Guid courseId, Guid sessionId) =>
        $"/api/courses/{courseId}/sessions/{sessionId}";
}
