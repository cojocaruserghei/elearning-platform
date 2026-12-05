using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Register;

public sealed record RegisterResult(
    bool Succeeded,
    AuthTokens? Tokens,
    RegisterError? Error)
{
    public static RegisterResult Success(AuthTokens tokens) =>
        new(true, tokens, null);

    public static RegisterResult Failure(RegisterError error) =>
        new(false, null, error);
}
