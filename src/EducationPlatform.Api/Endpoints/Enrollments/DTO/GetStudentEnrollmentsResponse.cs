namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

/// <summary>Same item shape as "my enrollments" (<see cref="MyEnrollmentResponse"/>).</summary>
public sealed record GetStudentEnrollmentsResponse(
    IReadOnlyList<MyEnrollmentResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages);
