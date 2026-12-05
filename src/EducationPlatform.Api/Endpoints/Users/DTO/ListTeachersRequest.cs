namespace EducationPlatform.Api.Endpoints.Users.DTO;

/// <summary>The query string of <c>GET /api/users/teachers</c> (007 FR-010).</summary>
public sealed class ListTeachersRequest
{
    /// <summary>Part of the display name or email, ignoring case.</summary>
    public string? Search { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
