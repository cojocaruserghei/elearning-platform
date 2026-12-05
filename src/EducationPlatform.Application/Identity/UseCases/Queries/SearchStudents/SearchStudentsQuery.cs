using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.SearchStudents;

/// <summary>
/// 008 FR-014: Active Students whose display name contains <see cref="Search"/> or whose email equals it,
/// for the teacher's invite picker. Teachers and Admins only.
/// </summary>
public sealed record SearchStudentsQuery(
    string Search,
    int PageNumber,
    int PageSize) : IRequest<SearchStudentsResult>;
