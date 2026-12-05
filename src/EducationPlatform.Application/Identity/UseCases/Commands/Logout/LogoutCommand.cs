using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Logout;

/// <summary>
/// 005 FR-006a: revokes the refresh token. Logout always succeeds, so it has no result or error
/// type: an unknown or missing token leaves nothing to revoke.
/// </summary>
public sealed record LogoutCommand(
    string? RefreshToken) : IRequest;
