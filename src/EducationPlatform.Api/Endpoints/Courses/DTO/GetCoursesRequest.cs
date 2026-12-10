namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed class GetCoursesRequest
{
    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    // 016 contracts/courses-list-api.md: optional filters, combined with AND. 020: the search matches the
    // title or the teacher's display name.
    public string? Search { get; set; }

    public string? Status { get; set; }

    public Guid? TeacherId { get; set; }

    // 020 contracts/courses-list-api.md: "newest" (the default) or "oldest", case ignored.
    public string? Sort { get; set; }

    // 027 contracts/course-teacher-api.md section 5: true keeps only courses whose teacher is inactive (Admins only).
    public bool InactiveTeacher { get; set; }
}
