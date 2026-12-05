using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;

/// <summary>
/// The current user's sessions starting in [<see cref="From"/>, <see cref="To"/>) (003 FR-013).
/// Both bounds are required; they are nullable only so a missing one fails validation (400).
/// </summary>
public sealed record GetMyCourseSessionsQuery(
    DateTimeOffset? From,
    DateTimeOffset? To,
    CourseSessionStatus? Status = null)
    : IRequest<GetMyCourseSessionsResult>;
