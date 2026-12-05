using EducationPlatform.Application.Identity.UseCases.Commands.Logout;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Identity;

/// <summary>
/// 005 FR-006a: revokes the refresh token from the cookie and clears the cookie. Anonymous, because
/// the access token may already have expired; the cookie is the credential.
/// </summary>
public sealed class LogoutEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/identity/logout");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        await sender.Send(new LogoutCommand(RefreshTokenCookie.Read(HttpContext.Request)), ct);

        RefreshTokenCookie.Clear(HttpContext.Response);
        await Send.NoContentAsync(ct);
    }
}
