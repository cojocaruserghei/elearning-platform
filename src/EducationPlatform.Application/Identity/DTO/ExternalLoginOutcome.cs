namespace EducationPlatform.Application.Identity.DTO;

/// <summary>
/// The result of creating an account with an external login, or of adding one (023 research R5).
/// <see cref="Duplicate"/> means another request already used the e-mail address or the login.
/// </summary>
public enum ExternalLoginOutcome
{
    Added,
    Duplicate
}
