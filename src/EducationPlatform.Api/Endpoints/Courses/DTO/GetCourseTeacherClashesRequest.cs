namespace EducationPlatform.Api.Endpoints.Courses.DTO;

/// <summary>Route and query string of <c>GET /api/courses/{id}/teacher-clashes</c> (027).</summary>
public sealed class GetCourseTeacherClashesRequest
{
    public Guid Id { get; set; }

    public Guid TeacherId { get; set; }
}
