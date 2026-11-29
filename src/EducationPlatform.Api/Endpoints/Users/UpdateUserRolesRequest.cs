namespace EducationPlatform.Api.Endpoints.Users;

public sealed class UpdateUserRolesRequest
{
    public Guid Id { get; set; }

    public List<string> Roles { get; set; } = [];
}
