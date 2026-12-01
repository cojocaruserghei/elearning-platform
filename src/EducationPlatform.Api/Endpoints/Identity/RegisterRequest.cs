namespace EducationPlatform.Api.Endpoints.Identity;

public sealed record RegisterRequest(
    string Email,
    string Password,
    string? DisplayName);
