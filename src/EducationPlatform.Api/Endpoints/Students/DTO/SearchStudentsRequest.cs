namespace EducationPlatform.Api.Endpoints.Students.DTO;

/// <summary>The query string of <c>GET /api/students</c> (008 FR-014).</summary>
public sealed class SearchStudentsRequest
{
    /// <summary>Part of a display name, or a whole email address.</summary>
    public string Search { get; set; } = string.Empty;

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
