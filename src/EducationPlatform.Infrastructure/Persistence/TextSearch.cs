namespace EducationPlatform.Infrastructure.Persistence;

/// <summary>
/// The shared "contains" search of the course lists (020 data-model.md "Matching rule (shared)"): letter case
/// and accents are ignored, and <c>%</c>, <c>_</c> and <c>\</c> match literally.
/// </summary>
/// <remarks>
/// EF Core can't translate a C# helper method into SQL, so each query writes the test inline:
/// <code>
/// EF.Functions.ILike(EF.Functions.Unaccent(value), EF.Functions.Unaccent(pattern), LikePatterns.EscapeCharacter)
/// </code>
/// A null value never matches, because ILIKE on NULL is not true. Needs the <c>unaccent</c> extension
/// (migration <c>AddUnaccentExtension</c>).
/// </remarks>
public static class TextSearch
{
    /// <summary>The ILIKE pattern that finds <paramref name="search"/> anywhere in a value.</summary>
    public static string Pattern(string search)
    {
        ArgumentNullException.ThrowIfNull(search);

        return "%" + LikePatterns.Escape(search.Trim()) + "%";
    }
}
