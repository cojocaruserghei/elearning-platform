namespace EducationPlatform.Api.Endpoints.Students.DTO;

public sealed record StudentListResponse(
    IReadOnlyList<StudentOptionResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages);
