using EducationPlatform.Application.Enrollments.DTO;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetCourseRoster;

public sealed record GetCourseRosterResult(
    IReadOnlyList<CourseRosterEntry>? Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    GetCourseRosterError? Error)
{
    public bool Succeeded => Items is not null;

    public int TotalPages =>
        PageSize == 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);

    public static GetCourseRosterResult Success(
        IReadOnlyList<CourseRosterEntry> items,
        int totalCount,
        int pageNumber,
        int pageSize) =>
        new(items, totalCount, pageNumber, pageSize, null);

    public static GetCourseRosterResult Failure(GetCourseRosterError error) =>
        new(null, 0, 0, 0, error);
}
