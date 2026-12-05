namespace EducationPlatform.Api.Endpoints.Identity.DTO;

/// <summary>The JSON body of <c>POST /api/identity/login</c> (005 FR-003).</summary>
public sealed record LoginRequest(
    string Email,
    string Password);
