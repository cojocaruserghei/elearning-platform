using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Commands.GoogleSignIn;

public sealed record GoogleSignInResult(
    bool Succeeded,
    AuthTokens? Tokens,
    GoogleSignInOutcome? Outcome,
    GoogleSignInError? Error)
{
    public static GoogleSignInResult Success(AuthTokens tokens, GoogleSignInOutcome outcome) =>
        new(true, tokens, outcome, null);

    public static GoogleSignInResult Failure(GoogleSignInError error) =>
        new(false, null, null, error);
}
