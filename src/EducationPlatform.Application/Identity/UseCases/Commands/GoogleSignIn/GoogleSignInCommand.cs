using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.GoogleSignIn;

/// <summary>
/// 023: signs in, connects or creates the account for a Google identity. <see cref="ProviderKey"/> is
/// Google's stable account id (<c>sub</c>). <see cref="PreferredLanguage"/> is the UI language when
/// the sign-in started (en, ro, ru or null), used only for a new account.
/// </summary>
public sealed record GoogleSignInCommand(
    string ProviderKey,
    string Email,
    bool EmailVerified,
    string? DisplayName,
    string? PreferredLanguage) : IRequest<GoogleSignInResult>;
