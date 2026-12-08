using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Identity.Emails;

/// <summary>
/// The warning that an existing account was just connected to Google (023 FR-013). Sent once, when the
/// connection is made. <see cref="ConnectedAt"/> is UTC, formatted like the notification e-mails. It
/// carries no link and nothing from Google.
/// </summary>
public sealed record GoogleAccountConnectedEmail(
    string DisplayName,
    string AccountEmail,
    string ConnectedAt) : IEmailMessage
{
    public static string TemplateName => "GoogleAccountConnected";
}
