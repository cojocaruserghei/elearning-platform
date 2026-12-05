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
        var result = await sender.Send(
            new GetMyEnrollmentsQuery(
                request.PageNumber,
                request.PageSize),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetMyEnrollmentsError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected my-enrollments error: {result.Error}");
            }
        }

        var response = new GetMyEnrollmentsResponse(
            result.Items!.Select(MyEnrollmentResponse.From).ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize,
            result.TotalPages);

        await Send.OkAsync(response, ct);
    }
}
