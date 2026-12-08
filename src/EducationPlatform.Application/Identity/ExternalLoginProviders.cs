namespace EducationPlatform.Application.Identity;

/// <summary>
/// The external sign-in providers the platform knows (023). The name is stored as the login provider of
/// a connected account.
/// </summary>
public static class ExternalLoginProviders
{
    public const string Google = "Google";

    /// <summary>The longest provider key (Google's <c>sub</c>) accepted (023 data-model.md).</summary>
    public const int MaxProviderKeyLength = 255;
}
