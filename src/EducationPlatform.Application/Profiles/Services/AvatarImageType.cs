using EducationPlatform.Application.Courses.Materials;

namespace EducationPlatform.Application.Profiles.Services;

/// <summary>The image formats an avatar can be uploaded in (FR-006).</summary>
public enum AvatarImageKind
{
    Jpeg,
    Png,
    Webp
}

/// <summary>The outcome of <see cref="AvatarImageType.Check"/>.</summary>
public enum AvatarTypeCheck
{
    Ok,
    EmptyFile,
    TypeNotAllowed,
    ContentMismatch
}

/// <summary>
/// Checks an avatar upload by its extension and first bytes, with 012's magic bytes (research R2). The
/// browser's content type is never trusted.
/// </summary>
public static class AvatarImageType
{
    private static readonly IReadOnlyDictionary<string, AvatarImageKind> Extensions =
        new Dictionary<string, AvatarImageKind>(StringComparer.Ordinal)
        {
            ["jpg"] = AvatarImageKind.Jpeg,
            ["jpeg"] = AvatarImageKind.Jpeg,
            ["png"] = AvatarImageKind.Png,
            ["webp"] = AvatarImageKind.Webp
        };

    /// <summary>The extensions accepted, lower-case, without the dot.</summary>
    public static IReadOnlyCollection<string> AllowedExtensions => [.. Extensions.Keys];

    public static string ContentTypeOf(AvatarImageKind kind) => kind switch
    {
        AvatarImageKind.Jpeg => "image/jpeg",
        AvatarImageKind.Png => "image/png",
        _ => "image/webp"
    };

    /// <summary>
    /// Checks <paramref name="content"/> (seekable; left at position 0) against the extension of
    /// <paramref name="fileName"/>.
    /// </summary>
    public static (AvatarTypeCheck Check, AvatarImageKind? Kind) Check(Stream content, string fileName)
    {
        ArgumentNullException.ThrowIfNull(content);

        var extension = FileTypeDetector.GetExtension(fileName);
        if (extension is null || !Extensions.TryGetValue(extension, out var kind))
        {
            return (AvatarTypeCheck.TypeNotAllowed, null);
        }

        return FileTypeDetector.Check(content, fileName) switch
        {
            FileTypeCheck.Ok => (AvatarTypeCheck.Ok, kind),
            FileTypeCheck.EmptyFile => (AvatarTypeCheck.EmptyFile, null),
            FileTypeCheck.ExtensionNotAllowed => (AvatarTypeCheck.TypeNotAllowed, null),
            _ => (AvatarTypeCheck.ContentMismatch, null)
        };
    }

    /// <summary>The format given by the first bytes, or null for anything else. Leaves the stream at 0.</summary>
    public static AvatarImageKind? Sniff(Stream content)
    {
        foreach (var (extension, kind) in new[] { ("jpg", AvatarImageKind.Jpeg), ("png", AvatarImageKind.Png), ("webp", AvatarImageKind.Webp) })
        {
            if (FileTypeDetector.Check(content, "avatar." + extension) == FileTypeCheck.Ok)
            {
                return kind;
            }
        }

        return null;
    }
}
