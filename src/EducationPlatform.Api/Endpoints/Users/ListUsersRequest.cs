namespace EducationPlatform.Api.Endpoints.Users;

public sealed class ListUsersRequest
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
