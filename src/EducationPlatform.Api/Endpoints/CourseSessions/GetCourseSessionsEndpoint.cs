using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetCourseSessions;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

public sealed class GetCourseSessionsEndpoint(ISender sender)
    : EndpointWithoutRequest<GetCourseSessionsResponse>
{
    public override void Configure()
    {
        Get("/api/courses/{CourseId:guid}/sessions");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var courseId = Route<Guid>("CourseId");

        var result = await sender.Send(
            new GetCourseSessionsQuery(courseId),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetCourseSessionsError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case GetCourseSessionsError.CourseNotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected course sessions error: {result.Error}");
            }
        }

        var response = new GetCourseSessionsResponse(
            result.Sessions!
                .Select(session => new CourseSessionItemResponse(
                    session.Id,
                    session.CourseId,
                    session.Title,
                    session.Description,
                    session.StartsAt,
                    session.EndsAt,
                    session.Status.ToString(),
                    session.CreatedAt,
                    session.UpdatedAt,
                    result.ClassroomOf(session.Id)?.ClassroomId,
                    result.ClassroomOf(session.Id)?.HasChat ?? false))
                .ToList());

        await Send.OkAsync(response, ct);
    }
}
