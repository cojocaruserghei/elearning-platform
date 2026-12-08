using EducationPlatform.Api.Endpoints.Identity.DTO;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.Interfaces;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;

namespace EducationPlatform.Api.Endpoints.Identity;

/// <summary>
/// 023 research R3 step 1: sends the browser to Google. Opened by a link (a page navigation), so every
/// answer is a redirect. The checked <c>from</c>, <c>returnTo</c> and language ride in the protected
/// state and come back to <see cref="GoogleSignInCompleteEndpoint"/>.
/// </summary>
public sealed class GoogleSignInStartEndpoint(IExternalSignInProviders providers)
    : Endpoint<GoogleSignInStartRequest>
{
    public override void Configure()
    {
        Get(GoogleSignInRedirects.StartPath);
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting(IdentityRateLimiting.PolicyName));
    }

    public override async Task HandleAsync(GoogleSignInStartRequest req, CancellationToken ct)
    {
        var from = GoogleSignInRedirects.From(req.From);

        if (!providers.IsConfigured(ExternalLoginProviders.Google))
        {
            await Send.RedirectAsync(
                GoogleSignInRedirects.Failure(from, GoogleSignInRedirects.Codes.Unavailable));
            return;
        }

        var properties = new AuthenticationProperties { RedirectUri = GoogleSignInRedirects.CompletePath };
        properties.Items[GoogleSignInRedirects.FromKey] = from;
        properties.Items[GoogleSignInRedirects.ReturnToKey] = GoogleSignInRedirects.SafeReturnTo(req.ReturnTo);
        properties.Items[GoogleSignInRedirects.LanguageKey] = GoogleSignInRedirects.Language(req.Language);

        await HttpContext.ChallengeAsync(GoogleDefaults.AuthenticationScheme, properties);

        // The handler sets the 302 and Location without starting the response; without this FastEndpoints
        // sends 204 No Content in its place and the browser stays on the page.
        HttpContext.MarkResponseStart();
    }
}
