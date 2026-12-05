using EducationPlatform.Infrastructure.Email;
using Microsoft.Extensions.Options;

namespace EducationPlatform.UnitTests.Infrastructure.Email;

public sealed class EmailTemplateRendererTests
{
    private static readonly IReadOnlyDictionary<string, Type> NoTypes = new Dictionary<string, Type>();

    private static readonly Dictionary<string, string> Sources = new()
    {
        ["_layout.en.html"] = "<div class=\"layout\">{{ fromName }}|{{ body | raw }}{% if unsubscribeUrl %}|<a href=\"{{ unsubscribeUrl }}\">Unsubscribe</a>{% endif %}</div>",
        ["_layout.en.txt"] = "{{ fromName }}\n{{ body | raw }}{% if unsubscribeUrl %}\nUnsubscribe: {{ unsubscribeUrl }}{% endif %}",
        ["_layout.ro.html"] = "<div lang=\"ro\">{{ body | raw }}</div>",
        ["_layout.ro.txt"] = "RO {{ body | raw }}",
        ["Sample/en.subject"] = "Hello {{ name }}\r\nBcc: evil@example.com",
        ["Sample/en.html"] = "<p>Hi {{ name }}, course {{ course.title }}, {{ count }}</p>",
        ["Sample/en.txt"] = "Hi {{ name }}, course {{ course.title }}, {{ count }}",
        ["Sample/ro.subject"] = "Salut {{ name }}",
        ["Sample/ro.html"] = "<p>Salut {{ name }}</p>",
        ["Sample/ro.txt"] = "Salut {{ name }}"
    };

    private const string Model = """{"name":"<script>\"x\"</script>","course":{"title":"C# & .NET"},"count":3}""";

    [Fact]
    public void Render_Model_FillsCamelCaseMembersInsideTheLayout()
    {
        var rendered = Renderer().Render("Sample", "en", """{"name":"Ana","course":{"title":"Math"},"count":3}""", null);

        Assert.Equal("Hello Ana Bcc: evil@example.com", rendered.Subject);
        Assert.Equal("<div class=\"layout\">Education Platform|<p>Hi Ana, course Math, 3</p></div>", rendered.Html);
        Assert.StartsWith("Education Platform\nHi Ana, course Math, 3", rendered.Text);
    }

    [Fact]
    public void Render_UnsafeValues_AreEncodedInHtmlButPlainInTextAndSubject()
    {
        var rendered = Renderer().Render("Sample", "en", Model, null);

        Assert.DoesNotContain("<script>", rendered.Html);
        Assert.Contains("&lt;script&gt;&quot;x&quot;&lt;/script&gt;", rendered.Html);
        Assert.Contains("C# &amp; .NET", rendered.Html);
        Assert.Contains("<script>\"x\"</script>", rendered.Text);
        Assert.Contains("C# & .NET", rendered.Text);
        Assert.StartsWith("Hello <script>\"x\"</script>", rendered.Subject);
    }

    [Fact]
    public void Render_SubjectWithLineBreaks_IsOneLine()
    {
        var rendered = Renderer().Render("Sample", "en", Model, null);

        Assert.DoesNotContain('\r', rendered.Subject);
        Assert.DoesNotContain('\n', rendered.Subject);
    }

    [Fact]
    public void Render_UnsubscribeUrl_AddsFooterLink()
    {
        var rendered = Renderer().Render("Sample", "en", Model, "https://app.example.com/u?t=1&x=2");

        Assert.Contains("<a href=\"https://app.example.com/u?t=1&amp;x=2\">Unsubscribe</a>", rendered.Html);
        Assert.Contains("Unsubscribe: https://app.example.com/u?t=1&x=2", rendered.Text);
    }

    [Fact]
    public void Render_Language_PicksThatLanguagesBodyAndLayout()
    {
        var rendered = Renderer().Render("Sample", "ro", Model, null);

        Assert.StartsWith("Salut", rendered.Subject);
        Assert.StartsWith("<div lang=\"ro\"><p>Salut", rendered.Html);
        Assert.StartsWith("RO Salut", rendered.Text);
    }

    [Fact]
    public void Render_MissingTemplate_ThrowsRenderError()
    {
        Assert.Throws<EmailRenderException>(() => Renderer().Render("Unknown", "en", Model, null));
    }

    [Fact]
    public void Render_MissingLanguage_ThrowsRenderError()
    {
        Assert.Throws<EmailRenderException>(() => Renderer().Render("Sample", "ru", Model, null));
    }

    [Fact]
    public void Render_InvalidTemplate_ThrowsRenderError()
    {
        var sources = new Dictionary<string, string>(Sources) { ["Sample/en.html"] = "{{ name " };

        Assert.Throws<EmailRenderException>(() => Renderer(sources).Render("Sample", "en", Model, null));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    public void Render_InvalidModel_ThrowsRenderError(string modelJson)
    {
        Assert.Throws<EmailRenderException>(() => Renderer().Render("Sample", "en", modelJson, null));
    }

    private static EmailTemplateRenderer Renderer(Dictionary<string, string>? sources = null) =>
        new(
            EmailTemplateCatalog.FromSources(NoTypes, sources ?? Sources),
            Options.Create(new EmailSettings()));
}
