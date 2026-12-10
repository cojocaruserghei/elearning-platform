namespace EducationPlatform.Api.Endpoints.Courses.DTO;

/// <summary>Route of <c>GET /api/courses/{id}/teacher-changes</c> (027).</summary>
public sealed class GetCourseTeacherChangesRequest
{
    public Guid Id { get; set; }
}
