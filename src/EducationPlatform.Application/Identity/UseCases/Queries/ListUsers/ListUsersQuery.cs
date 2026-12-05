using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.ListUsers;

/// <summary>
/// 005 US5, Gap 10 and 014 FR-009: the admin's user list. <see cref="Status"/> is <c>active</c>,
/// <c>inactive</c> or empty for both.
/// </summary>
public sealed record ListUsersQuery(
    string? Search,
    string? Role,
    string? Status,
    int PageNumber,
    int PageSize) : IRequest<ListUsersResult>;
