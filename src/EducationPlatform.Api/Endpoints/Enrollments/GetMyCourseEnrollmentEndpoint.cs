using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyCourseEnrollment;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Enrollments;

public sealed class GetMyCourseEnrollmentEndpoint(ISender sender)
    : Endpoint<GetMyCourseEnrollmentRequest, EnrollmentResponse>
{
    public const string RouteTemplate = "/api/courses/{id:guid}/enrollments/me";

    public override void Configure()
    {
        Get(RouteTemplate);
        Policies("AuthenticatedUser");
    }

    public static string PathFor(Guid courseId) =>
        $"/api/courses/{courseId}/enrollments/me";

    public override async Task HandleAsync(
        GetMyCourseEnrollmentRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GetMyCourseEnrollmentQuery(request.Id),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetMyCourseEnrollmentError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case GetMyCourseEnrollmentError.NotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected my-course-enrollment error: {result.Error}");
            }
        }

        await Send.OkAsync(EnrollmentResponse.From(result.Enrollment!), ct);
    }
}
