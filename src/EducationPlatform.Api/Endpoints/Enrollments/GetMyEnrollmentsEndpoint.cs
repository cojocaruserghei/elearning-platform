using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyEnrollments;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Enrollments;

public sealed class GetMyEnrollmentsEndpoint(ISender sender)
    : Endpoint<GetMyEnrollmentsRequest, GetMyEnrollmentsResponse>
{
    public override void Configure()
    {
        Get("/api/me/enrollments");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(
        GetMyEnrollmentsRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await sender.Send(
                new GetMyEnrollmentsQuery(
                    request.PageNumber,
                    request.PageSize),
                ct);

            var response = new GetMyEnrollmentsResponse(
                result.Items.Select(item => new MyEnrollmentResponse(
                    item.Enrollment.Id,
                    item.Enrollment.CourseId,
                    item.Enrollment.Status.ToString(),
                    item.Enrollment.EnrolledAt,
                    item.Enrollment.WithdrawnAt,
                    item.CourseTitle,
                    item.CourseDescription)).ToList(),
                result.TotalCount,
                result.PageNumber,
                result.PageSize,
                (int)Math.Ceiling(
                    (double)result.TotalCount / result.PageSize));

            await Send.OkAsync(response, ct);
        }
        catch (UnauthorizedAccessException)
        {
            await Send.ForbiddenAsync(ct);
        }
    }
}
