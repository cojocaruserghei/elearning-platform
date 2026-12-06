namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed class GetCoursesRequest
{
    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    // 016 contracts/courses-list-api.md: optional filters, combined with AND.
    public string? Search { get; set; }

    public string? Status { get; set; }

    public Guid? TeacherId { get; set; }
}
