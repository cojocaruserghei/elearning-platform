using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;
using EducationPlatform.Domain.Enums;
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
        var status = ParseStatus(request.Status);

        if (ValidationFailed)
        {
            await Send.ErrorsAsync(cancellation: ct);
            return;
        }

        var result = await sender.Send(
            new GetCoursesQuery(
                request.PageNumber,
                request.PageSize,
                request.Search,
                status,
                request.TeacherId),
            ct);

        var response = new GetCoursesResponse(
            result.Items.Select(item => new CourseListItemResponse(
                item.Course.Id,
                item.Course.Title,
                item.Course.Description,
                item.Course.TeacherId,
                item.TeacherDisplayName,
                item.Course.Status.ToString(),
                item.Course.CreatedAt,
                item.Course.UpdatedAt)).ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize,
            result.TotalPages);

        await Send.OkAsync(response, ct);
    }

    /// <summary>
    /// A status name, case ignored. Numbers and unknown names are validation errors (016 contracts/courses-list-api.md).
    /// </summary>
    private CourseStatus? ParseStatus(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (Enum.TryParse<CourseStatus>(value, ignoreCase: true, out var status) &&
            Enum.IsDefined(status) &&
            !value.Trim().All(char.IsAsciiDigit))
        {
            return status;
        }

        AddError(r => r.Status!, $"'{value}' is not a course status.");
        return null;
    }
}
