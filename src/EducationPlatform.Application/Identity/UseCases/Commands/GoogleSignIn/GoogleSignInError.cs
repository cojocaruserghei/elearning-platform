namespace EducationPlatform.Application.Identity.UseCases.Commands.GoogleSignIn;

public enum GoogleSignInError
{
    /// <summary>Google did not report the e-mail address as verified (FR-005).</summary>
    EmailNotVerified,

    /// <summary>The account is deactivated (FR-007, BR-002).</summary>
    AccountDeactivated,

    /// <summary>The account is already connected to a different Google account (BR-004).</summary>
    AlreadyConnected
}
