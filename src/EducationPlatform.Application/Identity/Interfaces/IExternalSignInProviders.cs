namespace EducationPlatform.Application.Identity.Interfaces;

/// <summary>The external sign-in providers that are configured (023 research R10).</summary>
public interface IExternalSignInProviders
{
    /// <summary>Provider names from <see cref="ExternalLoginProviders"/>; empty when none is configured.</summary>
    IReadOnlyList<string> Configured { get; }

    bool IsConfigured(string provider);
}
