namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed class CreateCourseRequest
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid? TeacherId { get; set; }
}
