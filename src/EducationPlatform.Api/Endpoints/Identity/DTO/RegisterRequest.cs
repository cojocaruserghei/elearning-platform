namespace EducationPlatform.Api.Endpoints.Identity.DTO;

/// <summary>
/// The JSON body of <c>POST /api/identity/register</c> (005 FR-001). The display name defaults to the
/// email.
/// </summary>
public sealed record RegisterRequest(
    string Email,
    string Password,
    string? DisplayName);
