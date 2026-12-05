using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.RefreshTokens;

/// <summary>
/// 005 FR-005, FR-006a: trades a refresh token for new tokens. The old refresh token is revoked
/// (rotation). <see cref="RefreshToken"/> is null when the request had no refresh cookie.
/// </summary>
public sealed record RefreshTokensCommand(
    string? RefreshToken) : IRequest<RefreshTokensResult>;
