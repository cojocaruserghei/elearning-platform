using System.Security.Claims;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Identity.UseCases.Commands.GoogleSignIn;
using FastEndpoints;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Codes = EducationPlatform.Api.Endpoints.Identity.GoogleSignInRedirects.Codes;

namespace EducationPlatform.Api.Endpoints.Identity;

/// <summary>
/// 023 research R3 step 3: reads the Google identity from the short-lived external cookie, deletes the
/// cookie whatever happens, and signs in through <see cref="GoogleSignInCommand"/>. Success sets the
/// usual refresh cookie and opens the SPA's completion page; each refusal returns to the starting page
/// with its code (contracts/google-sign-in-api.md).
/// </summary>
public sealed class GoogleSignInCompleteEndpoint(ISender sender, IExternalSignInProviders providers)
    : EndpointWithoutRequest
{
    public const string EmailVerifiedClaim = "email_verified";

    public override void Configure()
    {
        Get(GoogleSignInRedirects.CompletePath);
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting(IdentityRateLimiting.PolicyName));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        // Without Google configured the external scheme does not exist (contracts: "Not configured").
        if (!providers.IsConfigured(ExternalLoginProviders.Google))
        {
            await RedirectAsync(GoogleSignInRedirects.Failure(null, Codes.Unavailable));
            return;
        }

        var external = await HttpContext.AuthenticateAsync(IdentityConstants.ExternalScheme);
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        // Expired, reused or never set: nobody is signed in by it (spec edge case "replayed return").
        if (!external.Succeeded || external.Principal is null)
        {
            await RedirectAsync(GoogleSignInRedirects.Failure(null, Codes.Cancelled));
            return;
        }

        var properties = external.Properties;
        var from = GoogleSignInRedirects.Item(properties, GoogleSignInRedirects.FromKey);
        var principal = external.Principal;

        var providerKey = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = principal.FindFirstValue(ClaimTypes.Email);

        // Spec US1 scenario 3: no e-mail address shared reads as cancelled.
        if (string.IsNullOrWhiteSpace(providerKey) || string.IsNullOrWhiteSpace(email))
        {
            await RedirectAsync(GoogleSignInRedirects.Failure(from, Codes.Cancelled));
            return;
        }

        var command = new GoogleSignInCommand(
            providerKey,
            email,
            IsVerified(principal.FindFirstValue(EmailVerifiedClaim)),
            principal.FindFirstValue(ClaimTypes.Name),
            GoogleSignInRedirects.Language(GoogleSignInRedirects.Item(properties, GoogleSignInRedirects.LanguageKey)));

        GoogleSignInResult result;

        try
        {
            result = await sender.Send(command, ct);
        }
        catch (ValidationException)
        {
            await RedirectAsync(GoogleSignInRedirects.Failure(from, Codes.Cancelled));
            return;
        }

        if (!result.Succeeded)
        {
            var code = result.Error switch
            {
                GoogleSignInError.EmailNotVerified => Codes.Unverified,
                GoogleSignInError.AccountDeactivated => Codes.Deactivated,
                GoogleSignInError.AlreadyConnected => Codes.Conflict,
                _ => throw new InvalidOperationException($"Unexpected Google sign-in error: {result.Error}")
            };

            await RedirectAsync(GoogleSignInRedirects.Failure(from, code));
            return;
        }

        // FR-008: the same refresh cookie as a password sign-in; the SPA gets the access token from it.
        RefreshTokenCookie.Issue(HttpContext.Response, result.Tokens!);

        await RedirectAsync(GoogleSignInRedirects.Complete(
            GoogleSignInRedirects.Item(properties, GoogleSignInRedirects.ReturnToKey)));
    }

    /// <summary>Research R9: Google sends <c>true</c>; a missing or unreadable value is not verified.</summary>
    public static bool IsVerified(string? value) =>
        bool.TryParse(value, out var verified) && verified;

    private Task RedirectAsync(string location) => Send.RedirectAsync(location);
}
