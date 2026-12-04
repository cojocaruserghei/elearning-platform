namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed class ReassignCourseTeacherRequest
{
    public Guid Id { get; set; }

    public Guid TeacherId { get; set; }
}
