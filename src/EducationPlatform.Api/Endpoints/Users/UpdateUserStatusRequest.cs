namespace EducationPlatform.Api.Endpoints.Users;

public sealed class UpdateUserStatusRequest
{
    public Guid Id { get; set; }

    public bool IsActive { get; set; }
}
