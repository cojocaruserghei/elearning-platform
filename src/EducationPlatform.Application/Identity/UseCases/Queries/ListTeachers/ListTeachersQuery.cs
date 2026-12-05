using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.ListTeachers;

/// <summary>
/// 007 FR-010: active users in the Teacher role, for the Admin's teacher picker. <see cref="Search"/>
/// matches part of the display name or email, ignoring case.
/// </summary>
public sealed record ListTeachersQuery(
    string? Search,
    int PageNumber,
    int PageSize) : IRequest<ListTeachersResult>;
