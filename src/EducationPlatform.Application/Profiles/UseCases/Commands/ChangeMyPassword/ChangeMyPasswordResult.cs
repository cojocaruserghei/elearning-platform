using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.ChangeMyPassword;

/// <summary><see cref="Tokens"/> is the new pair for the current session.</summary>
public sealed record ChangeMyPasswordResult(
    bool Succeeded,
    AuthTokens? Tokens,
    ChangeMyPasswordError? Error,
    IReadOnlyList<string> Messages)
{
    public static ChangeMyPasswordResult Success(AuthTokens tokens) => new(true, tokens, null, []);

    public static ChangeMyPasswordResult Failure(ChangeMyPasswordError error, IReadOnlyList<string>? messages = null) =>
        new(false, null, error, messages ?? []);
}
