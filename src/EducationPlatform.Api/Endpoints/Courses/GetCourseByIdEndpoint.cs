using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseById;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Courses;

public sealed class GetCourseByIdEndpoint(ISender sender)
: Endpoint<GetCourseByIdRequest, GetCourseByIdResponse>
{
    public override async Task HandleAsync(GetCourseByIdRequest req, CancellationToken ct)
    {
        var course = await sender.Send(
            new GetCourseByIdQuery(req.Id),
            ct);

        if (course is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var response = new GetCourseByIdResponse(
            course.Id,
            course.Title,
            course.Description,
            course.TeacherId,
            course.Status.ToString(),
            course.CreatedAt,
            course.UpdatedAt);

        await Send.OkAsync(response, ct);

    }

    public override void Configure()
    {
        Get("/api/courses/{id:guid}");
        Policies("AuthenticatedUser");
    }
}
