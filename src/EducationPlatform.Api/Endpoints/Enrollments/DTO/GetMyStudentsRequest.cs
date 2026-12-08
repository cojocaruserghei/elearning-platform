namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

/// <summary>018 contracts/teacher-students-api.md query parameters.</summary>
public sealed class GetMyStudentsRequest
{
    public string? Search { get; set; }

    public Guid? CourseId { get; set; }

    /// <summary><c>all</c>, <c>enrolled</c> or <c>left</c>, case ignored.</summary>
    public string? Status { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
