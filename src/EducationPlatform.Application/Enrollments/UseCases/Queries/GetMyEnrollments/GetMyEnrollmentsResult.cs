using EducationPlatform.Application.Enrollments.DTO;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyEnrollments;

public sealed record GetMyEnrollmentsResult(
    IReadOnlyList<EnrollmentWithCourse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);
