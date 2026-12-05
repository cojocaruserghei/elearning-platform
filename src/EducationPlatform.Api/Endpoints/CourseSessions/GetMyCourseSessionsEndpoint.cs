using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

public sealed class GetMyCourseSessionsEndpoint(
    ISender sender)
    : Endpoint<GetMyCourseSessionsRequest, GetMyCourseSessionsResponse>
{
    public override void Configure()
    {
        Get("/api/me/course-sessions");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(
        GetMyCourseSessionsRequest req,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GetMyCourseSessionsQuery(req.From, req.To, req.Status),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetMyCourseSessionsError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected my course sessions error: {result.Error}");
            }
        }

        var response = new GetMyCourseSessionsResponse(
            result.Sessions
                .Select(item => new MyCourseSessionItemResponse(
                    item.Session.Id,
                    item.Session.CourseId,
                    item.CourseTitle,
                    item.TeacherDisplayName,
                    item.Session.Title,
                    item.Session.Description,
                    item.Session.StartsAt,
                    item.Session.EndsAt,
                    item.Session.Status.ToString(),
                    item.LiveClassroomId))
                .ToList());

        await Send.OkAsync(response, ct);
    }
}
