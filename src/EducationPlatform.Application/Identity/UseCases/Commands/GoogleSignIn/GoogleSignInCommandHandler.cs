using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Emails;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Profiles;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Identity.UseCases.Commands.GoogleSignIn;

/// <summary>
/// 023 research R5: find the account by its Google login, else connect the account with the same
/// verified e-mail address, else create a Student. Then issue the same tokens as a password sign-in.
/// Logs only the outcome and the platform user id (FR-011, research R11).
/// </summary>
public sealed class GoogleSignInCommandHandler(
    IIdentityService identityService,
    IAuthTokenService authTokenService,
    IEmailOutbox emailOutbox,
    TimeProvider timeProvider,
    ILogger<GoogleSignInCommandHandler> logger)
    : IRequestHandler<GoogleSignInCommand, GoogleSignInResult>
{
    private const string Provider = ExternalLoginProviders.Google;

    public async Task<GoogleSignInResult> Handle(
        GoogleSignInCommand request,
        CancellationToken cancellationToken)
    {
        // Step 1 (FR-005): an unverified address cannot be trusted to match or create anything.
        if (!request.EmailVerified)
        {
            return Refuse(GoogleSignInError.EmailNotVerified, userId: null);
        }

        // A duplicate means another first sign-in for the same person won a race; the second look
        // finds what it created (research R5 "Races").
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var result = await ResolveAsync(request, cancellationToken);

            if (result is not null)
            {
                return result;
            }
        }

        throw new InvalidOperationException("A Google sign-in kept colliding with another sign-in.");
    }

    /// <summary>Returns null when a write lost a race and the lookups must run again.</summary>
    private async Task<GoogleSignInResult?> ResolveAsync(
        GoogleSignInCommand request,
        CancellationToken cancellationToken)
    {
        // Step 2 (FR-003, FR-006): found by Google's stable id; the platform address is not changed.
        var connected = await identityService.FindByLoginAsync(Provider, request.ProviderKey, cancellationToken);

        if (connected is not null)
        {
            return connected.IsActive
                ? await SignInAsync(connected.Id, GoogleSignInOutcome.SignedIn, cancellationToken)
                : Refuse(GoogleSignInError.AccountDeactivated, connected.Id);
        }

        var email = request.Email.Trim();

        // Step 3 (FR-004, BR-004): an existing account with the same verified address.
        var matching = await identityService.FindByEmailAsync(email, cancellationToken);

        if (matching is not null)
        {
            if (!matching.IsActive)
            {
                return Refuse(GoogleSignInError.AccountDeactivated, matching.Id);
            }

            if (await identityService.HasLoginAsync(matching.Id, Provider, cancellationToken))
            {
                return Refuse(GoogleSignInError.AlreadyConnected, matching.Id);
            }

            // FR-013: queued first, so the login and the e-mail are stored by the same save (research R6).
            emailOutbox.Enqueue(
                new GoogleAccountConnectedEmail(
                    matching.DisplayName,
                    matching.Email,
                    EmailTimes.DateTime(timeProvider.GetUtcNow())),
                new EmailRecipient(matching.Email, matching.DisplayName),
                new EmailOptions(matching.PreferredLanguage));

            var added = await identityService.AddLoginAsync(
                matching.Id,
                Provider,
                request.ProviderKey,
                cancellationToken);

            return added == ExternalLoginOutcome.Added
                ? await SignInAsync(matching.Id, GoogleSignInOutcome.Connected, cancellationToken)
                : null;
        }

        // Step 4 (FR-002, BR-001): a new Student with no password.
        var userId = await identityService.CreateStudentWithLoginAsync(
            email,
            DisplayName(request.DisplayName, email),
            request.PreferredLanguage is { } language && ProfileRules.IsLanguage(language) ? language : "en",
            Provider,
            request.ProviderKey,
            cancellationToken);

        return userId is null
            ? null
            : await SignInAsync(userId.Value, GoogleSignInOutcome.Created, cancellationToken);
    }

    private async Task<GoogleSignInResult> SignInAsync(
        Guid userId,
        GoogleSignInOutcome outcome,
        CancellationToken cancellationToken)
    {
        // Step 5 (FR-008): the same tokens as a password sign-in.
        var tokens = await authTokenService.IssueAsync(userId, cancellationToken);

        logger.LogInformation("Google sign-in {Outcome} for user {UserId}.", outcome, userId);

        return GoogleSignInResult.Success(tokens, outcome);
    }

    private GoogleSignInResult Refuse(GoogleSignInError error, Guid? userId)
    {
        logger.LogInformation("Google sign-in refused: {Error} (user {UserId}).", error, userId);

        return GoogleSignInResult.Failure(error);
    }

    /// <summary>The Google name, else the address, as for sign-up by password without a name.</summary>
    private static string DisplayName(string? name, string email)
    {
        var displayName = string.IsNullOrWhiteSpace(name) ? email : name.Trim();

        return displayName.Length <= IdentityRules.MaxDisplayNameLength
            ? displayName
            : displayName[..IdentityRules.MaxDisplayNameLength];
    }
}
