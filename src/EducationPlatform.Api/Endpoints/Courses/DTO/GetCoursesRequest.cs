namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed class GetCoursesRequest
{
    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}
