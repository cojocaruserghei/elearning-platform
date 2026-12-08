using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.Interfaces;

namespace EducationPlatform.Infrastructure.Identity;

/// <summary>The providers whose credentials are configured (023 research R8, R10).</summary>
public sealed class ExternalSignInProviders(GoogleSignInOptions googleOptions) : IExternalSignInProviders
{
    public IReadOnlyList<string> Configured { get; } =
        googleOptions.IsConfigured ? [ExternalLoginProviders.Google] : [];

    public bool IsConfigured(string provider) =>
        Configured.Contains(provider, StringComparer.Ordinal);
}
