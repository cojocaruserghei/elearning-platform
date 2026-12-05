namespace EducationPlatform.Application.Identity.DTO;

/// <summary>
/// The admin user list filter (005 Gap 10, 014 FR-009). <see cref="Search"/> matches part of the
/// email or display name, ignoring case.
/// </summary>
public sealed record UserListFilter(
    string? Search,
    string? Role,
    bool? IsActive,
    int PageNumber,
    int PageSize);
