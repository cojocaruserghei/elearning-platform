namespace EducationPlatform.Api.Endpoints.Identity.DTO;

/// <summary>
/// 023 contracts/google-sign-in-api.md: the configured external sign-in providers, from the closed set
/// <c>Google</c>. Empty when none is configured.
/// </summary>
public sealed record ExternalProvidersResponse(IReadOnlyList<string> Providers);
