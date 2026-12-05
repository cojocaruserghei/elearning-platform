using System.Text.RegularExpressions;

namespace EducationPlatform.Application.Catalog;

/// <summary>
/// Turns a Markdown course description into a short plain-text excerpt for the catalog list (006
/// research R5). The output is plain text and the client shows it as text, so a construct this misses
/// can at worst leave a stray symbol; it can never become markup.
/// </summary>
public static partial class MarkdownExcerpt
{
    public const int DefaultMaxLength = 300;

    private const string Ellipsis = "…";
    private const int TimeoutMilliseconds = 1000;

    /// <summary>
    /// Removes Markdown and HTML, collapses whitespace and cuts the text to <paramref name="maxLength"/>
    /// characters. A cut text ends with "…", which counts toward the limit. Returns null when nothing
    /// is left.
    /// </summary>
    public static string? From(string? markdown, int maxLength = DefaultMaxLength)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, 2);

        if (string.IsNullOrWhiteSpace(markdown))
        {
            return null;
        }

        var text = markdown.Replace("\r\n", "\n", StringComparison.Ordinal);

        text = CodeFence().Replace(text, " ");
        text = HtmlTag().Replace(text, " ");
        text = Image().Replace(text, " ");
        text = InlineLink().Replace(text, "$1");
        text = ReferenceLink().Replace(text, "$1");
        text = LinkDefinition().Replace(text, " ");
        text = HorizontalRule().Replace(text, " ");
        text = Heading().Replace(text, string.Empty);
        text = BlockQuote().Replace(text, string.Empty);
        text = ListMarker().Replace(text, string.Empty);
        text = InlineCode().Replace(text, "$1");
        text = Strong().Replace(text, "$2");
        text = Strikethrough().Replace(text, "$1");
        text = StarEmphasis().Replace(text, "$1");
        text = UnderscoreEmphasis().Replace(text, "$1");
        text = Whitespace().Replace(text, " ").Trim();

        if (text.Length == 0)
        {
            return null;
        }

        return text.Length <= maxLength ? text : Cut(text, maxLength);
    }

    private static string Cut(string text, int maxLength)
    {
        var length = maxLength - Ellipsis.Length;

        // Never split a surrogate pair.
        if (char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        return text[..length].TrimEnd() + Ellipsis;
    }

    [GeneratedRegex(@"^[ \t]*(```|~~~)[^\n]*\n.*?(^[ \t]*\1[ \t]*$|\z)", RegexOptions.Multiline | RegexOptions.Singleline, TimeoutMilliseconds)]
    private static partial Regex CodeFence();

    [GeneratedRegex(@"<[^<>]*>", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex HtmlTag();

    [GeneratedRegex(@"!\[[^\]]*\]\([^)]*\)", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex Image();

    [GeneratedRegex(@"\[([^\]]*)\]\([^)]*\)", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex InlineLink();

    [GeneratedRegex(@"\[([^\]]+)\]\[[^\]]*\]", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex ReferenceLink();

    [GeneratedRegex(@"^[ \t]*\[[^\]]+\]:[ \t]*\S+.*$", RegexOptions.Multiline, TimeoutMilliseconds)]
    private static partial Regex LinkDefinition();

    [GeneratedRegex(@"^[ \t]*([-*_])([ \t]*\1){2,}[ \t]*$", RegexOptions.Multiline, TimeoutMilliseconds)]
    private static partial Regex HorizontalRule();

    [GeneratedRegex(@"^[ \t]{0,3}#{1,6}[ \t]+", RegexOptions.Multiline, TimeoutMilliseconds)]
    private static partial Regex Heading();

    [GeneratedRegex(@"^[ \t]*(>[ \t]?)+", RegexOptions.Multiline, TimeoutMilliseconds)]
    private static partial Regex BlockQuote();

    [GeneratedRegex(@"^[ \t]*([-*+]|\d{1,9}[.)])[ \t]+", RegexOptions.Multiline, TimeoutMilliseconds)]
    private static partial Regex ListMarker();

    [GeneratedRegex(@"`+([^`]*)`+", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex InlineCode();

    [GeneratedRegex(@"(\*\*|__)(.+?)\1", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex Strong();

    [GeneratedRegex(@"~~(.+?)~~", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex Strikethrough();

    [GeneratedRegex(@"\*([^*\n]+)\*", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex StarEmphasis();

    [GeneratedRegex(@"(?<![\p{L}\p{N}])_([^_\n]+)_(?![\p{L}\p{N}])", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex UnderscoreEmphasis();

    [GeneratedRegex(@"\s+", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex Whitespace();
}
