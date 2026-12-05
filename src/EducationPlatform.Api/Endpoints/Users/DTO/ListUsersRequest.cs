namespace EducationPlatform.Api.Endpoints.Users.DTO;

/// <summary>The query string of <c>GET /api/users</c> (005 Gap 10, 014 FR-009).</summary>
public sealed class ListUsersRequest
{
    /// <summary>Part of the email or display name, ignoring case.</summary>
    public string? Search { get; set; }

    /// <summary><c>Admin</c>, <c>Teacher</c> or <c>Student</c>.</summary>
    public string? Role { get; set; }

    /// <summary><c>active</c> or <c>inactive</c>; empty for both.</summary>
    public string? Status { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
