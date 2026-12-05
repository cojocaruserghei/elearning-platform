using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Queries.SearchStudents;

public sealed record SearchStudentsResult(
    bool Succeeded,
    IReadOnlyList<StudentOption>? Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    SearchStudentsError? Error)
{
    public int TotalPages =>
        PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;

    public static SearchStudentsResult Success(
        IReadOnlyList<StudentOption> items,
        int totalCount,
        int pageNumber,
        int pageSize) =>
        new(true, items, totalCount, pageNumber, pageSize, null);

    public static SearchStudentsResult Failure(SearchStudentsError error) =>
        new(false, null, 0, 0, 0, error);
}
