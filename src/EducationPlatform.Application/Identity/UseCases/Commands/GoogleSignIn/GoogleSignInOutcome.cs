namespace EducationPlatform.Application.Identity.UseCases.Commands.GoogleSignIn;

public enum GoogleSignInOutcome
{
    /// <summary>The account was found by its Google login (FR-003).</summary>
    SignedIn,

    /// <summary>A new Student account was created (FR-002).</summary>
    Created,

    /// <summary>An existing account was connected by its verified e-mail address (FR-004).</summary>
    Connected
}
