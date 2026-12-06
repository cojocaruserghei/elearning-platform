using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetLiveCourseSessions;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

/// <summary>Every session that is live right now, for the Admin's Live classes page (016 US2).</summary>
public sealed class GetLiveCourseSessionsEndpoint(
    ISender sender)
    : Endpoint<GetLiveCourseSessionsRequest, GetLiveCourseSessionsResponse>
{
    public override void Configure()
    {
        Get("/api/course-sessions/live");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(
        GetLiveCourseSessionsRequest req,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GetLiveCourseSessionsQuery(req.Page, req.PageSize),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetLiveCourseSessionsError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected live course sessions error: {result.Error}");
            }
        }

        var response = new GetLiveCourseSessionsResponse(
            result.Items
                .Select(item => new LiveCourseSessionResponse(
                    item.SessionId,
                    item.CourseId,
                    item.CourseTitle,
                    item.SessionTitle,
                    item.TeacherId,
                    item.TeacherDisplayName,
                    item.ScheduledStartsAt,
                    item.ScheduledEndsAt,
                    item.StartedAt,
                    item.LiveClassroomId))
                .ToList(),
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages);

        await Send.OkAsync(response, ct);
    }
}
