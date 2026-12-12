using EducationPlatform.Api.Endpoints.AdminDashboard.DTO;
using EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetEnrollmentTrend;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.AdminDashboard;

/// <summary>Enrollments and student registrations per day, week or month (028 US3).</summary>
public sealed class GetEnrollmentTrendEndpoint(ISender sender) : Endpoint<EnrollmentTrendRequest>
{
    public override void Configure()
    {
        Get("/api/admin/dashboard/trend");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(EnrollmentTrendRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new GetEnrollmentTrendQuery(req.Range, req.TimeZone), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetEnrollmentTrendError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected dashboard error: {result.Error}");
            }
        }

        await Send.OkAsync(
            EnrollmentTrendResponse.From(result),
            ct);
    }
}
