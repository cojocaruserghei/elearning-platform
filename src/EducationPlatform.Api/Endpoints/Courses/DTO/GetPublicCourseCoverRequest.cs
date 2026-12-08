namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed class GetPublicCourseCoverRequest
{
    public Guid CourseId { get; set; }

    public Guid CoverId { get; set; }

    public string Size { get; set; } = string.Empty;
}
