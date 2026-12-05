using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetStudentEnrollments;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Enrollments;

public sealed class GetStudentEnrollmentsEndpoint(ISender sender)
    : Endpoint<GetStudentEnrollmentsRequest, GetStudentEnrollmentsResponse>
{
    public override void Configure()
    {
        // AuthenticatedUser, not TeacherOrAdmin: FR-009d answers 404 (not 403) to everyone else.
        Get("/api/users/{id:guid}/enrollments");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(
        GetStudentEnrollmentsRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GetStudentEnrollmentsQuery(
                request.Id,
                request.PageNumber,
                request.PageSize),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetStudentEnrollmentsError.NotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected student enrollments error: {result.Error}");
            }
        }

        var response = new GetStudentEnrollmentsResponse(
            result.Items!.Select(MyEnrollmentResponse.From).ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize,
            result.TotalPages);

        await Send.OkAsync(response, ct);
    }
}
