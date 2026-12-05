using EducationPlatform.Application.Enrollments.DTO;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyEnrollments;

public sealed record GetMyEnrollmentsResult(
    IReadOnlyList<EnrollmentWithCourse>? Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    GetMyEnrollmentsError? Error)
{
    public bool Succeeded => Items is not null;

    public int TotalPages =>
        PageSize == 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);

    public static GetMyEnrollmentsResult Success(
        IReadOnlyList<EnrollmentWithCourse> items,
        int totalCount,
        int pageNumber,
        int pageSize) =>
        new(items, totalCount, pageNumber, pageSize, null);

    public static GetMyEnrollmentsResult Failure(GetMyEnrollmentsError error) =>
        new(null, 0, 0, 0, error);
}
