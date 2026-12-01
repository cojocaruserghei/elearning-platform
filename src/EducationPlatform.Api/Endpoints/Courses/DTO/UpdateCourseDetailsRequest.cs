namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed class UpdateCourseDetailsRequest
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }
}
