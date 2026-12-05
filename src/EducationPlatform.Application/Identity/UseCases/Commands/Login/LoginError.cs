namespace EducationPlatform.Application.Identity.UseCases.Commands.Login;

public enum LoginError
{
    /// <summary>
    /// Unknown email, wrong password, inactive or locked-out user: one error for all, so the
    /// response doesn't say which (005 Gap 7).
    /// </summary>
    InvalidCredentials
}
