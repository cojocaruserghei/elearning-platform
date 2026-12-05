namespace EducationPlatform.Application.Notifications.UseCases.Commands.Unsubscribe;

public enum UnsubscribeError
{
    /// <summary>Missing, malformed, tampered or signed with an unknown key: all the same to the caller.</summary>
    InvalidToken
}
