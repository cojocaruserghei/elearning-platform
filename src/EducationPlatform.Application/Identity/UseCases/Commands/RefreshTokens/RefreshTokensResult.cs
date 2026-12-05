using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Commands.RefreshTokens;

public sealed record RefreshTokensResult(
    bool Succeeded,
    AuthTokens? Tokens,
    RefreshTokensError? Error)
{
    public static RefreshTokensResult Success(AuthTokens tokens) =>
        new(true, tokens, null);

    public static RefreshTokensResult Failure(RefreshTokensError error) =>
        new(false, null, error);
}
