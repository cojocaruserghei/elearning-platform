using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

public sealed class GetMyCourseSessionsEndpoint(
    ISender sender)
    : EndpointWithoutRequest<GetMyCourseSessionsResponse>
{
    public override void Configure()
    {
        Get("/api/me/course-sessions");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(
            new GetMyCourseSessionsQuery(),
            ct);

        if (!result.IsSuccess)
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        var response = new GetMyCourseSessionsResponse(
            result.Sessions
                .Select(item => new MyCourseSessionItemResponse(
                    item.Session.Id,
                    item.Session.CourseId,
                    item.CourseTitle,
                    item.Session.Title,
                    item.Session.Description,
                    item.Session.StartsAt,
                    item.Session.EndsAt,
                    item.Session.Status.ToString()))
                .ToList());

        await Send.OkAsync(response, ct);
    }
}
