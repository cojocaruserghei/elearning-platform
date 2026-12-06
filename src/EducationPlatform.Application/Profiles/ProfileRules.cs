using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Profiles;

/// <summary>The profile rules shared by the use cases and the profile store (spec 014, data-model.md).</summary>
public static class ProfileRules
{
    /// <summary>data-model.md <c>ApplicationUser.Bio</c>.</summary>
    public const int MaxBioLength = 500;

    /// <summary>data-model.md <c>ApplicationUser.PreferredLanguage</c>: the email languages.</summary>
    public static IReadOnlyList<string> Languages => EmailLanguages.All;

    public const int LanguageLength = 2;

    /// <summary>data-model.md <c>ApplicationUser.AvatarKey</c> and <c>ApplicationUser.PendingAvatarKey</c>.</summary>
    public const int MaxAvatarKeyLength = 200;

    /// <summary>The content type of every stored avatar (research R3).</summary>
    public const string AvatarContentType = "image/webp";

    public static bool IsLanguage(string? language) =>
        language is not null && Languages.Contains(language, StringComparer.Ordinal);

    /// <summary>Trims a bio; empty or whitespace becomes null (research R11).</summary>
    public static string? NormalizeBio(string? bio) =>
        string.IsNullOrWhiteSpace(bio) ? null : bio.Trim();
}
