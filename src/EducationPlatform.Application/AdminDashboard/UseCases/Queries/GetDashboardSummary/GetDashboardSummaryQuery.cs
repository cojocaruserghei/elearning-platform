using MediatR;

namespace EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetDashboardSummary;

/// <summary>028 US1: the headline figures of the whole platform, for Admins.</summary>
public sealed record GetDashboardSummaryQuery : IRequest<GetDashboardSummaryResult>;
