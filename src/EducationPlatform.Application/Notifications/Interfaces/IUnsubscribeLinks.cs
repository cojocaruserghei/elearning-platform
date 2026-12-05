namespace EducationPlatform.Application.Notifications.Interfaces;

/// <summary>
/// The two unsubscribe URLs of a user's optional emails (research R10): <see cref="OneClickUrl"/> for
/// the List-Unsubscribe header (the API), <see cref="PageUrl"/> for the footer link (the frontend page).
/// </summary>
public sealed record UnsubscribeLinks(Uri OneClickUrl, Uri PageUrl);

public interface IUnsubscribeLinks
{
    UnsubscribeLinks For(Guid userId);

    /// <summary>The user ID the token was signed for, or null for any token that doesn't verify.</summary>
    Guid? Verify(string token);
}
