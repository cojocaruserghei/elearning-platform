using System.Text.RegularExpressions;

namespace EducationPlatform.Application.Catalog;

/// <summary>
/// Turns a Markdown course description into a short one-line excerpt for the catalog list (006
/// research R5). Block syntax, links, images and HTML are removed; inline emphasis and code markers
/// (<c>**strong**</c>, <c>*em*</c>, <c>_em_</c>, <c>`code`</c>) are kept so the client can render them.
/// HTML is always removed and the client renders without raw HTML, so a missed construct can at worst
/// leave a stray symbol; it can never become markup.
/// </summary>
public static partial class MarkdownExcerpt
{
    public const int DefaultMaxLength = 300;

    private const string Ellipsis = "…";
    private const int TimeoutMilliseconds = 1000;

    /// <summary>
    /// Removes block Markdown and HTML, keeps inline emphasis and code, collapses whitespace and cuts the
    /// text to <paramref name="maxLength"/> characters without splitting an inline span. A cut text ends
    /// with "…", which counts toward the limit. Returns null when nothing is left.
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
        text = Strikethrough().Replace(text, "$1");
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

        // Never split an inline span, which would leave an unmatched marker: cut before it instead.
        // A span that starts the text is cut anyway, since nothing would be left otherwise.
        foreach (Match span in InlineSpan().Matches(text))
        {
            if (span.Index >= length)
            {
                break;
            }

            if (span.Index + span.Length > length && span.Index > 0)
            {
                length = span.Index;
                break;
            }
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

    [GeneratedRegex(@"~~(.+?)~~", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex Strikethrough();

    // Inline code, strong, then single-marker emphasis; the first alternative that matches wins.
    [GeneratedRegex(@"(`+).+?\1|(\*\*|__).+?\2|\*[^*]+\*|(?<![\p{L}\p{N}])_[^_]+_(?![\p{L}\p{N}])", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex InlineSpan();

    [GeneratedRegex(@"\s+", RegexOptions.None, TimeoutMilliseconds)]
    private static partial Regex Whitespace();
}
