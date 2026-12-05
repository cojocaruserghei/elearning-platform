using EducationPlatform.Application.Enrollments.DTO;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetStudentEnrollments;

public sealed record GetStudentEnrollmentsResult(
    IReadOnlyList<EnrollmentWithCourse>? Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    GetStudentEnrollmentsError? Error)
{
    public bool Succeeded => Items is not null;

    public int TotalPages =>
        PageSize == 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);

    public static GetStudentEnrollmentsResult Success(
        IReadOnlyList<EnrollmentWithCourse> items,
        int totalCount,
        int pageNumber,
        int pageSize) =>
        new(items, totalCount, pageNumber, pageSize, null);

    public static GetStudentEnrollmentsResult Failure(GetStudentEnrollmentsError error) =>
        new(null, 0, 0, 0, error);
}
