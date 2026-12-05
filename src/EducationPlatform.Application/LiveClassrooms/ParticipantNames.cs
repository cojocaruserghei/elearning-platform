namespace EducationPlatform.Application.LiveClassrooms;

public static class ParticipantNames
{
    /// <summary>
    /// 004 FR-004a: a user without a display name takes part as "Participant" plus the first 4 characters
    /// of their user ID. Two users can get the same name; the user ID stays the real identity.
    /// </summary>
    public static string Resolve(Guid userId, string? displayName) =>
        string.IsNullOrWhiteSpace(displayName)
            ? $"Participant {userId.ToString("N")[..4]}"
            : displayName.Trim();
}
