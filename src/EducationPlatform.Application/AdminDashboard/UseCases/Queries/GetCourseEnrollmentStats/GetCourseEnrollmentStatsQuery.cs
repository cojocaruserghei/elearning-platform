using MediatR;

namespace EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetCourseEnrollmentStats;

/// <summary>028 US2: courses grouped by number of enrolled students, and the five with the most.</summary>
public sealed record GetCourseEnrollmentStatsQuery : IRequest<GetCourseEnrollmentStatsResult>;
