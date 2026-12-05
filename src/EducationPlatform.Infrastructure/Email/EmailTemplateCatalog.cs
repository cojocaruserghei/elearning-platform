using System.Reflection;
using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Infrastructure.Email;

/// <summary>
/// Knows every email type (each <see cref="IEmailMessage"/> in the Application assembly) and the
/// Liquid files embedded under <c>Email/Templates</c> (spec 009 research R5). Template keys are
/// <c>&lt;TemplateName&gt;/&lt;lang&gt;.subject|html|txt</c> and <c>_layout.&lt;lang&gt;.html|txt</c>.
/// </summary>
public sealed class EmailTemplateCatalog
{
    public const string Subject = "subject";
    public const string Html = "html";
    public const string Text = "txt";

    private const string ResourcePrefix = "EducationPlatform.Infrastructure.Email.Templates.";
    private const string ResourceSuffix = ".liquid";

    private readonly IReadOnlyDictionary<string, string> sources;

    public EmailTemplateCatalog()
        : this(FindMessageTypes(typeof(IEmailMessage).Assembly), LoadEmbeddedSources(typeof(EmailTemplateCatalog).Assembly))
    {
    }

    private EmailTemplateCatalog(
        IReadOnlyDictionary<string, Type> messageTypes,
        IReadOnlyDictionary<string, string> sources)
    {
        MessageTypes = messageTypes;
        this.sources = sources;
    }

    /// <summary>Template name → message record type.</summary>
    public IReadOnlyDictionary<string, Type> MessageTypes { get; }

    /// <summary>Builds a catalog from in-memory sources, keyed as described on the class. For tests.</summary>
    public static EmailTemplateCatalog FromSources(
        IReadOnlyDictionary<string, Type> messageTypes,
        IReadOnlyDictionary<string, string> sources) =>
        new(messageTypes, sources);

    public static string BodyKey(string template, string language, string part) =>
        $"{template}/{language}.{part}";

    public static string LayoutKey(string language, string part) =>
        $"_layout.{language}.{part}";

    public string? GetSource(string key) =>
        sources.TryGetValue(key, out var source) ? source : null;

    /// <summary>
    /// Every key that should exist and doesn't: the two layouts per language, and the three files per
    /// message type and language. Startup fails when this isn't empty.
    /// </summary>
    public IReadOnlyList<string> FindMissing()
    {
        var missing = new List<string>();

        foreach (var language in EmailLanguages.All)
        {
            foreach (var part in new[] { Html, Text })
            {
                if (!sources.ContainsKey(LayoutKey(language, part)))
                {
                    missing.Add(LayoutKey(language, part));
                }
            }

            foreach (var template in MessageTypes.Keys)
            {
                foreach (var part in new[] { Subject, Html, Text })
                {
                    var key = BodyKey(template, language, part);
                    if (!sources.ContainsKey(key))
                    {
                        missing.Add(key);
                    }
                }
            }
        }

        return missing;
    }

    public static IReadOnlyDictionary<string, Type> FindMessageTypes(Assembly assembly)
    {
        var types = new Dictionary<string, Type>(StringComparer.Ordinal);

        foreach (var type in assembly.GetTypes())
        {
            if (type.IsAbstract || type.IsInterface || !typeof(IEmailMessage).IsAssignableFrom(type))
            {
                continue;
            }

            var name = (string?)type
                .GetProperty(nameof(IEmailMessage.TemplateName), BindingFlags.Public | BindingFlags.Static)
                ?.GetValue(null);

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException($"Email message {type.Name} has no TemplateName.");
            }

            if (!types.TryAdd(name, type))
            {
                throw new InvalidOperationException(
                    $"Email messages {types[name].Name} and {type.Name} share the template name {name}.");
            }
        }

        return types;
    }

    private static Dictionary<string, string> LoadEmbeddedSources(Assembly assembly)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var resource in assembly.GetManifestResourceNames())
        {
            if (!resource.StartsWith(ResourcePrefix, StringComparison.Ordinal) ||
                !resource.EndsWith(ResourceSuffix, StringComparison.Ordinal))
            {
                continue;
            }

            var key = ToKey(resource[ResourcePrefix.Length..^ResourceSuffix.Length]);

            using var stream = assembly.GetManifestResourceStream(resource)!;
            using var reader = new StreamReader(stream);
            result[key] = reader.ReadToEnd();
        }

        return result;
    }

    // "TestEmail.en.subject" → "TestEmail/en.subject"; "_layout.en.html" stays as it is.
    private static string ToKey(string name)
    {
        if (name.StartsWith("_layout.", StringComparison.Ordinal))
        {
            return name;
        }

        var parts = name.Split('.');
        return parts.Length == 3 ? $"{parts[0]}/{parts[1]}.{parts[2]}" : name;
    }
}
