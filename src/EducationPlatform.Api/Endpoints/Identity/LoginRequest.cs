namespace EducationPlatform.Api.Endpoints.Identity;

public sealed record LoginRequest(
    string Email,
    string Password);
