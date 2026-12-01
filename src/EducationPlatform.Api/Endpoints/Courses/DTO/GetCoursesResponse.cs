namespace EducationPlatform.Api.Endpoints.Courses.DTO;

public sealed record GetCoursesResponse(
    IReadOnlyList<CourseListItemResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages);
