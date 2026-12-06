namespace EducationPlatform.Infrastructure.Persistence;

/// <summary>
/// Makes user text safe inside a SQL LIKE or ILIKE pattern, so <c>%</c>, <c>_</c> and <c>\</c> match
/// literally (016 contracts/courses-list-api.md). Use <see cref="EscapeCharacter"/> as the escape character.
/// </summary>
public static class LikePatterns
{
    public const string EscapeCharacter = "\\";

    public static string Escape(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal);
    }
}
