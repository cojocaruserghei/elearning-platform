namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

public sealed record GetCourseRosterResponse(
    IReadOnlyList<CourseRosterEntryResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages);
