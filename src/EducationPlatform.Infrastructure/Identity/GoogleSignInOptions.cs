namespace EducationPlatform.Infrastructure.Identity;

/// <summary>
/// The Google OAuth client (023 research R8), from User Secrets or environment variables, never from a
/// committed file. Google sign-in is on only when both values are set.
/// </summary>
public sealed class GoogleSignInOptions
{
    public const string SectionName = "Authentication:Google";

    public string? ClientId { get; set; }

    public string? ClientSecret { get; set; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}
