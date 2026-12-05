namespace EducationPlatform.Application.Identity.DTO;

public sealed record UserListPage(
    IReadOnlyList<UserAccount> Items,
    int TotalCount);
