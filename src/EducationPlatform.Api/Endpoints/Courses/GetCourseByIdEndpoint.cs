using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Covers;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseById;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Courses;

public sealed class GetCourseByIdEndpoint(ISender sender, CourseCoverUrls coverUrls, ICurrentUser currentUser)
: Endpoint<GetCourseByIdRequest, GetCourseByIdResponse>
{
    public override async Task HandleAsync(GetCourseByIdRequest req, CancellationToken ct)
    {
        var details = await sender.Send(
            new GetCourseByIdQuery(req.Id),
            ct);

        if (details is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var course = details.Course;

        var response = new GetCourseByIdResponse(
            course.Id,
            course.Title,
            course.Description,
            course.TeacherId,
            course.Status.ToString(),
            course.CreatedAt,
            course.UpdatedAt,
            coverUrls.For(course.Id, course.CoverId, course.Status, CourseCoverSize.Card),
            coverUrls.For(course.Id, course.CoverId, course.Status, CourseCoverSize.Banner),
            CanManage(course) ? course.CoverUploadStatus?.ToString() : null,
            details.TeacherDisplayName,
            details.TeacherIsActive);

        await Send.OkAsync(response, ct);

    }

    // 019 contracts: the upload status is for the owner and Admins only (Teachers see only their own courses).
    private bool CanManage(Course course) =>
        currentUser.IsInRole("Admin") ||
        (currentUser.IsInRole("Teacher") && course.TeacherId == currentUser.UserId);

    public override void Configure()
    {
        Get("/api/courses/{id:guid}");
        Policies("AuthenticatedUser");
    }
}
