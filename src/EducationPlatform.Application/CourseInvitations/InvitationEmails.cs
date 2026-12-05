using System.Net.Mail;

namespace EducationPlatform.Application.CourseInvitations;

/// <summary>Normalizing and checking invited addresses (research R6 step 2).</summary>
public static class InvitationEmails
{
    /// <summary>Trimmed and lowercased with the invariant culture, the stored form of an invited email.</summary>
    public static string Normalize(string email)
    {
        ArgumentNullException.ThrowIfNull(email);

        return email.Trim().ToLowerInvariant();
    }

    /// <summary>
    /// True for a normalized address of at most <see cref="InvitationRules.MaxEmailLength"/> characters
    /// that the 009 outbox accepts as is (a single plain address, no display name).
    /// </summary>
    public static bool IsValid(string normalizedEmail) =>
        !string.IsNullOrEmpty(normalizedEmail) &&
        normalizedEmail.Length <= InvitationRules.MaxEmailLength &&
        normalizedEmail.IndexOf('@') > 0 &&
        normalizedEmail.IndexOf('@') == normalizedEmail.LastIndexOf('@') &&
        normalizedEmail.IndexOf('@') < normalizedEmail.Length - 1 &&
        !normalizedEmail.Any(char.IsWhiteSpace) &&
        MailAddress.TryCreate(normalizedEmail, out var parsed) &&
        string.Equals(parsed.Address, normalizedEmail, StringComparison.Ordinal);
}
