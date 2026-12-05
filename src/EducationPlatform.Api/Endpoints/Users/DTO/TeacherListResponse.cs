namespace EducationPlatform.Api.Endpoints.Users.DTO;

public sealed record TeacherListResponse(
    IReadOnlyList<TeacherOptionResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages);
