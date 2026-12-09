using EducationPlatform.Application.Catalog;

namespace EducationPlatform.UnitTests.Application.Catalog;

/// <summary>
/// 006 research R5: the catalog list excerpt is one line of at most 300 characters that keeps only
/// inline emphasis and code.
/// </summary>
public sealed class MarkdownExcerptTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \r\n\t ")]
    [InlineData("<br/>")]
    public void From_NothingLeft_ReturnsNull(string? markdown)
    {
        Assert.Null(MarkdownExcerpt.From(markdown));
    }

    [Theory]
    [InlineData("# Intro to Algebra", "Intro to Algebra")]
    [InlineData("~~old~~ new", "old new")]
    [InlineData("Read [the guide](https://example.test/guide) first", "Read the guide first")]
    [InlineData("See [docs][1]\n\n[1]: https://example.test", "See docs")]
    [InlineData("Logo ![alt text](https://example.test/a.png) here", "Logo here")]
    [InlineData("- one\n- two\n1. three", "one two three")]
    [InlineData("> quoted\n> text", "quoted text")]
    [InlineData("Before\n\n---\n\nAfter", "Before After")]
    [InlineData("Before\n```js\nalert(1)\n```\nAfter", "Before After")]
    [InlineData("Hi <script>alert(1)</script> there", "Hi alert(1) there")]
    [InlineData("<b onclick=\"x()\">Bold</b>", "Bold")]
    [InlineData("Line one\r\n\r\n   Line   two", "Line one Line two")]
    public void From_RemovesMarkdownAndHtml(string markdown, string expected)
    {
        Assert.Equal(expected, MarkdownExcerpt.From(markdown));
    }

    [Theory]
    [InlineData("Learn **linear** and *quadratic* equations", "Learn **linear** and *quadratic* equations")]
    [InlineData("Some __strong__ and _soft_ words, snake_case_name kept", "Some __strong__ and _soft_ words, snake_case_name kept")]
    [InlineData("Use `x = 2` here", "Use `x = 2` here")]
    [InlineData("## Learn **fast**\n\n- with *care*", "Learn **fast** with *care*")]
    [InlineData("Read [**the guide**](https://example.test) first", "Read **the guide** first")]
    public void From_KeepsInlineEmphasisAndCode(string markdown, string expected)
    {
        Assert.Equal(expected, MarkdownExcerpt.From(markdown));
    }

    [Fact]
    public void From_CutDoesNotSplitAnInlineSpan()
    {
        // The bold span runs across the cut point, so the cut moves to before it.
        var text = new string('a', 290) + " **bold words here**";

        var excerpt = MarkdownExcerpt.From(text)!;

        Assert.Equal(new string('a', 290) + "…", excerpt);
    }

    [Fact]
    public void From_ResultNeverContainsAngleBrackets()
    {
        var excerpt = MarkdownExcerpt.From("<img src=x onerror=alert(1)> <a href='javascript:x'>link</a>");

        Assert.Equal("link", excerpt);
    }

    [Fact]
    public void From_ExactlyMaxLength_IsNotCut()
    {
        var text = new string('a', 300);

        Assert.Equal(text, MarkdownExcerpt.From(text));
    }

    [Fact]
    public void From_LongerThanMaxLength_IsCutWithEllipsisWithinTheLimit()
    {
        var text = string.Join(' ', Enumerable.Repeat("word", 200));

        var excerpt = MarkdownExcerpt.From(text);

        Assert.NotNull(excerpt);
        Assert.True(excerpt.Length <= 300);
        Assert.EndsWith("…", excerpt);
        Assert.StartsWith("word word", excerpt);
        Assert.DoesNotContain(" …", excerpt);
    }

    [Fact]
    public void From_DoesNotSplitASurrogatePair()
    {
        // 298 letters, then an emoji (two UTF-16 units) across the cut point.
        var text = new string('a', 298) + "😀" + "tail";

        var excerpt = MarkdownExcerpt.From(text)!;

        Assert.True(excerpt.Length <= 300);
        Assert.EndsWith("…", excerpt);
        Assert.False(char.IsHighSurrogate(excerpt[^2]));
    }
}
