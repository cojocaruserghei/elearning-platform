namespace EducationPlatform.Application.Common.Email;

/// <summary>The languages every email template exists in. Anything else falls back to English.</summary>
public static class EmailLanguages
{
    public const string En = "en";
    public const string Ro = "ro";
    public const string Ru = "ru";

    public static IReadOnlyList<string> All { get; } = [En, Ro, Ru];

    /// <summary>
    /// Maps a language tag to en, ro or ru: <c>ro-MD</c> → <c>ro</c>, <c>RU</c> → <c>ru</c>, and
    /// <c>null</c>, blank or an unsupported tag → <c>en</c>.
    /// </summary>
    public static string Normalize(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return En;
        }

        var primary = language.Trim().Split('-', '_')[0].ToLowerInvariant();

        return primary switch
        {
            Ro => Ro,
            Ru => Ru,
            _ => En
        };
    }
}
