namespace EducationPlatform.Api.Endpoints.Profiles.DTO;

/// <summary>The JSON body of <c>PUT /api/me/profile</c>.</summary>
public sealed record UpdateMyProfileRequest(string DisplayName, string? Bio, string? PreferredLanguage);
