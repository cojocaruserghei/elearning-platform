using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Courses;

public sealed class GetCoursesEndpoint(ISender sender)
    : Endpoint<GetCoursesRequest, GetCoursesResponse>
{
    public override void Configure()
    {
        Get("/api/courses");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(
        GetCoursesRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GetCoursesQuery(
                request.PageNumber,
                request.PageSize),
            ct);

        var response = new GetCoursesResponse(
            result.Items.Select(course => new CourseListItemResponse(
                course.Id,
                course.Title,
                course.Description,
                course.TeacherId,
                course.Status.ToString(),
                course.CreatedAt,
                course.UpdatedAt)).ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize,
            result.TotalPages);

        await Send.OkAsync(response, ct);
    }
}
