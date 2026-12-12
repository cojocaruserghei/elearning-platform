using MediatR;

namespace EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetEnrollmentTrend;

/// <summary>
/// 028 US3: enrollments and student registrations per period. <see cref="Range"/> is the name of a
/// <see cref="Models.TrendRange"/>, the last 30 days when missing; <see cref="TimeZone"/> is an IANA ID.
/// </summary>
public sealed record GetEnrollmentTrendQuery(
    string? Range,
    string? TimeZone) : IRequest<GetEnrollmentTrendResult>;
