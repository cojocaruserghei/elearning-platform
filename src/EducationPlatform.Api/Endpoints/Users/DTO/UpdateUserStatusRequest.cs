namespace EducationPlatform.Api.Endpoints.Users.DTO;

/// <summary><c>PUT /api/users/{id}/status</c>.</summary>
public sealed class UpdateUserStatusRequest
{
    public Guid Id { get; set; }

    public bool IsActive { get; set; }
}
