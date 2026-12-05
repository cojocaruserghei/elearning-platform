namespace EducationPlatform.Application.Identity.UseCases.Queries.GetCurrentUser;

public enum GetCurrentUserError
{
    Unauthenticated,

    /// <summary>The token is still valid, but the user was deleted.</summary>
    UserNotFound
}
