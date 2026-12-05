namespace EducationPlatform.Application.Identity.UseCases.Commands.RefreshTokens;

public enum RefreshTokensError
{
    /// <summary>
    /// Missing, unknown, expired or revoked token, a changed security stamp, or an inactive user.
    /// </summary>
    InvalidRefreshToken
}
