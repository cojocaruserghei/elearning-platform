using EducationPlatform.Api.Endpoints.AdminDashboard.DTO;
using EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetDashboardSummary;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.AdminDashboard;

/// <summary>The headline figures of the whole platform (028 US1).</summary>
public sealed class GetDashboardSummaryEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/admin/dashboard/summary");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetDashboardSummaryQuery(), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetDashboardSummaryError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected dashboard error: {result.Error}");
            }
        }

        await Send.OkAsync(
            DashboardSummaryResponse.From(result.Counts!, result.GeneratedAt),
            ct);
    }
}
