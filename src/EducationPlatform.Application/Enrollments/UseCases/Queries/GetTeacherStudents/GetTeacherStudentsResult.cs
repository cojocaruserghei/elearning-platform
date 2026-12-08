using EducationPlatform.Application.Enrollments.DTO;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetTeacherStudents;

public sealed record GetTeacherStudentsResult(
    IReadOnlyList<TeacherStudent>? Items,
    IReadOnlyList<TeacherCourseOption> Courses,
    int TotalCount,
    int Page,
    int PageSize,
    GetTeacherStudentsError? Error)
{
    public bool Succeeded => Items is not null;

    public int TotalPages =>
        PageSize == 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);

    public static GetTeacherStudentsResult Success(
        IReadOnlyList<TeacherStudent> items,
        IReadOnlyList<TeacherCourseOption> courses,
        int totalCount,
        int page,
        int pageSize) =>
        new(items, courses, totalCount, page, pageSize, null);

    public static GetTeacherStudentsResult Failure(GetTeacherStudentsError error) =>
        new(null, [], 0, 0, 0, error);
}
