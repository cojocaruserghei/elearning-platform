using System.Collections.Concurrent;
using System.Text.Encodings.Web;
using System.Text.Json;
using EducationPlatform.Application.Common.Email;
using Fluid;
using Fluid.Values;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Email;

/// <summary>
/// Renders an email from its stored model with Fluid (spec 009 research R5). Every model value is
/// HTML-encoded in the HTML body (FR-005); the subject and text body are plain. The body is wrapped in
/// the language's layout. Templates are parsed once and cached. Every template can use <c>fromName</c>
/// and <c>appUrl</c> (<c>Email:PublicBaseUrl</c>).
/// </summary>
public sealed class EmailTemplateRenderer(EmailTemplateCatalog catalog, IOptions<EmailSettings> settings)
    : IEmailTemplateRenderer
{
    private static readonly FluidParser Parser = new();

    private readonly TemplateOptions templateOptions = new TemplateOptionsBuilder().Build();
    private readonly ConcurrentDictionary<string, IFluidTemplate> cache = new(StringComparer.Ordinal);

    public RenderedEmail Render(string template, string language, string modelJson, string? unsubscribeUrl)
    {
        if (!EmailLanguages.All.Contains(language))
        {
            throw new EmailRenderException($"Unsupported email language '{language}'.");
        }

        var model = ReadModel(modelJson);
        var fromName = settings.Value.From.Name;

        var subject = OneLine(RenderPart(
            EmailTemplateCatalog.BodyKey(template, language, EmailTemplateCatalog.Subject),
            model,
            fromName,
            unsubscribeUrl,
            body: null,
            subject: null,
            NullEncoder.Default));

        var htmlBody = RenderPart(
            EmailTemplateCatalog.BodyKey(template, language, EmailTemplateCatalog.Html),
            model,
            fromName,
            unsubscribeUrl,
            body: null,
            subject,
            HtmlEncoder.Default);

        var textBody = RenderPart(
            EmailTemplateCatalog.BodyKey(template, language, EmailTemplateCatalog.Text),
            model,
            fromName,
            unsubscribeUrl,
            body: null,
            subject,
            NullEncoder.Default);

        var html = RenderPart(
            EmailTemplateCatalog.LayoutKey(language, EmailTemplateCatalog.Html),
            model: null,
            fromName,
            unsubscribeUrl,
            htmlBody,
            subject,
            HtmlEncoder.Default);

        var text = RenderPart(
            EmailTemplateCatalog.LayoutKey(language, EmailTemplateCatalog.Text),
            model: null,
            fromName,
            unsubscribeUrl,
            textBody,
            subject,
            NullEncoder.Default);

        return new RenderedEmail(subject, html, text.Trim() + Environment.NewLine);
    }

    /// <summary>Collapses CR, LF and runs of whitespace, so a subject can't add header lines.</summary>
    public static string OneLine(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private string RenderPart(
        string key,
        IReadOnlyDictionary<string, object?>? model,
        string fromName,
        string? unsubscribeUrl,
        string? body,
        string? subject,
        TextEncoder encoder)
    {
        var parsed = cache.GetOrAdd(key, Parse);
        var context = new TemplateContext(templateOptions);

        if (model is not null)
        {
            foreach (var (name, value) in model)
            {
                context.SetValue(name, FluidValue.Create(value, templateOptions));
            }
        }

        context.SetValue("fromName", StringValue.Create(fromName));

        // The frontend's origin, so templates can link to pages: {{ appUrl }}/courses/...
        context.SetValue("appUrl", StringValue.Create(settings.Value.PublicBaseUrl?.TrimEnd('/') ?? string.Empty));

        if (unsubscribeUrl is not null)
        {
            context.SetValue("unsubscribeUrl", StringValue.Create(unsubscribeUrl));
        }

        if (subject is not null)
        {
            context.SetValue("subject", StringValue.Create(subject));
        }

        if (body is not null)
        {
            // Already encoded by its own render; layouts print it with the raw filter.
            context.SetValue("body", StringValue.Create(body));
        }

        try
        {
            return parsed.Render(context, encoder);
        }
        catch (Exception exception) when (exception is not EmailRenderException)
        {
            throw new EmailRenderException($"Email template {key} failed to render.", exception);
        }
    }

    private IFluidTemplate Parse(string key)
    {
        var source = catalog.GetSource(key)
            ?? throw new EmailRenderException($"Email template {key} is missing.");

        if (!Parser.TryParse(source, out var template, out var error))
        {
            throw new EmailRenderException($"Email template {key} is invalid: {error}");
        }

        return template;
    }

    private static Dictionary<string, object?> ReadModel(string modelJson)
    {
        try
        {
            using var document = JsonDocument.Parse(modelJson);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new EmailRenderException("The email model must be a JSON object.");
            }

            return (Dictionary<string, object?>)ToValue(document.RootElement)!;
        }
        catch (JsonException exception)
        {
            throw new EmailRenderException("The email model is not valid JSON.", exception);
        }
    }

    private static object? ToValue(JsonElement element) =>
        element.ValueKind switch
        {
            JsonValueKind.Object => element.EnumerateObject()
                .ToDictionary(property => property.Name, property => ToValue(property.Value), StringComparer.Ordinal),
            JsonValueKind.Array => element.EnumerateArray().Select(ToValue).ToList(),
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.TryGetInt64(out var integer) ? integer : element.GetDecimal(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };
}
