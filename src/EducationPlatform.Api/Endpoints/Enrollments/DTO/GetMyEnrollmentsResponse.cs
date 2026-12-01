namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

public sealed record GetMyEnrollmentsResponse(
    IReadOnlyList<MyEnrollmentResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages);
