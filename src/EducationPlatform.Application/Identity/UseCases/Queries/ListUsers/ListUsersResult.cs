using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Queries.ListUsers;

public sealed record ListUsersResult(
    bool Succeeded,
    IReadOnlyList<UserAccount>? Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    ListUsersError? Error)
{
    public int TotalPages =>
        PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;

    public static ListUsersResult Success(
        IReadOnlyList<UserAccount> items,
        int totalCount,
        int pageNumber,
        int pageSize) =>
        new(true, items, totalCount, pageNumber, pageSize, null);

    public static ListUsersResult Failure(ListUsersError error) =>
        new(false, null, 0, 0, 0, error);
}
