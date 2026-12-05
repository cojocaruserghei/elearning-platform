namespace EducationPlatform.Api.Endpoints.Users.DTO;

public sealed record UserListResponse(
    IReadOnlyList<UserResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);
