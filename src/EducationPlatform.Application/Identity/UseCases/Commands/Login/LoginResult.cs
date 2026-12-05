using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Login;

public sealed record LoginResult(
    bool Succeeded,
    AuthTokens? Tokens,
    LoginError? Error)
{
    public static LoginResult Success(AuthTokens tokens) =>
        new(true, tokens, null);

    public static LoginResult Failure(LoginError error) =>
        new(false, null, error);
}
