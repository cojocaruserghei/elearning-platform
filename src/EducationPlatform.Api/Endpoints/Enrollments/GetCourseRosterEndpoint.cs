using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetCourseRoster;
using EducationPlatform.Application.Profiles.Services;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Enrollments;

public sealed class GetCourseRosterEndpoint(ISender sender, AvatarUrls avatarUrls)
    : Endpoint<GetCourseRosterRequest, GetCourseRosterResponse>
{
    public override void Configure()
    {
        Get("/api/courses/{id:guid}/enrollments");
        Policies("TeacherOrAdmin");
    }

    public override async Task HandleAsync(
        GetCourseRosterRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GetCourseRosterQuery(
                request.Id,
                request.PageNumber,
                request.PageSize),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetCourseRosterError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case GetCourseRosterError.CourseNotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected course roster error: {result.Error}");
            }
        }

        var response = new GetCourseRosterResponse(
            result.Items!.Select(entry => new CourseRosterEntryResponse(
                entry.StudentId,
                entry.DisplayName,
                entry.Email,
                entry.Status.ToString(),
                entry.EnrolledAt,
                entry.WithdrawnAt,
                entry.IsBlocked,
                avatarUrls.For(entry.AvatarKey))).ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize,
            result.TotalPages);

        await Send.OkAsync(response, ct);
    }
}
