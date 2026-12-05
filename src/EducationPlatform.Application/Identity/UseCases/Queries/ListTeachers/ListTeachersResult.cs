using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Queries.ListTeachers;

public sealed record ListTeachersResult(
    bool Succeeded,
    IReadOnlyList<TeacherOption>? Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    ListTeachersError? Error)
{
    public int TotalPages =>
        PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;

    public static ListTeachersResult Success(
        IReadOnlyList<TeacherOption> items,
        int totalCount,
        int pageNumber,
        int pageSize) =>
        new(true, items, totalCount, pageNumber, pageSize, null);

    public static ListTeachersResult Failure(ListTeachersError error) =>
        new(false, null, 0, 0, 0, error);
}
