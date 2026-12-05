using EducationPlatform.Application.Notifications.Interfaces;
using Links = EducationPlatform.Application.Notifications.Interfaces.UnsubscribeLinks;
using EducationPlatform.Infrastructure.Email;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Notifications;

/// <summary>
/// The two unsubscribe URLs (research R10): the one-click API endpoint for the List-Unsubscribe header,
/// and the frontend page for the footer link.
/// </summary>
public sealed class SignedUnsubscribeLinks(
    UnsubscribeTokenSigner signer,
    IOptions<NotificationSettings> notificationSettings,
    IOptions<EmailSettings> emailSettings) : IUnsubscribeLinks
{
    public const string OneClickPath = "/api/notifications/unsubscribe";
    public const string PagePath = "/unsubscribe";

    public Links For(Guid userId)
    {
        var token = Uri.EscapeDataString(signer.Sign(userId));

        return new Links(
            Build(notificationSettings.Value.ApiPublicBaseUrl, OneClickPath, token),
            Build(emailSettings.Value.PublicBaseUrl, PagePath, token));
    }

    public Guid? Verify(string token) => signer.Verify(token);

    private static Uri Build(string? baseUrl, string path, string token)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("The public base URL for unsubscribe links is not configured.");
        }

        return new Uri($"{baseUrl.TrimEnd('/')}{path}?token={token}", UriKind.Absolute);
    }
}
