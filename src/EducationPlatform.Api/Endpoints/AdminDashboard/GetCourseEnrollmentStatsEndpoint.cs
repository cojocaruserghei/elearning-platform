using EducationPlatform.Api.Endpoints.AdminDashboard.DTO;
using EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetCourseEnrollmentStats;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.AdminDashboard;

/// <summary>Courses by number of enrolled students, and the top five (028 US2).</summary>
public sealed class GetCourseEnrollmentStatsEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/admin/dashboard/course-enrollments");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetCourseEnrollmentStatsQuery(), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetCourseEnrollmentStatsError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected dashboard error: {result.Error}");
            }
        }

        await Send.OkAsync(
            CourseEnrollmentStatsResponse.From(result.SizeGroups!, result.TopCourses!, result.GeneratedAt),
            ct);
    }
}
