using EducationPlatform.Api.Services;
using EducationPlatform.Application.Identity.UseCases.Commands.RefreshTokens;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Identity;

/// <summary>
/// 005 FR-005, FR-006a, FR-006b: reads the refresh cookie, revokes that token, and returns a new
/// access token with a new refresh cookie. The request has no body.
/// </summary>
public sealed class RefreshTokenEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/identity/refresh");
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting(IdentityRateLimiting.PolicyName));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(
            new RefreshTokensCommand(RefreshTokenCookie.Read(HttpContext.Request)),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case RefreshTokensError.InvalidRefreshToken:
                    RefreshTokenCookie.Clear(HttpContext.Response);
                    await IdentityProblems.SendInvalidRefreshTokenAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected refresh error: {result.Error}");
            }
        }

        await Send.OkAsync(RefreshTokenCookie.Issue(HttpContext.Response, result.Tokens!), ct);
    }
}
