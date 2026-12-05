namespace EducationPlatform.Api.Endpoints.Users.DTO;

/// <summary>
/// <c>PUT /api/users/{id}/roles</c>: the user's full list of roles, which replaces the current one.
/// </summary>
public sealed class UpdateUserRolesRequest
{
    public Guid Id { get; set; }

    public List<string> Roles { get; set; } = [];
}
