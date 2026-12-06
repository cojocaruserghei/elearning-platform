using System.IO.Compression;

namespace EducationPlatform.Application.Courses.Materials;

/// <summary>The outcome of <see cref="FileTypeDetector.Check"/>.</summary>
public enum FileTypeCheck
{
    Ok,
    EmptyFile,
    ExtensionNotAllowed,
    ContentMismatch
}

/// <summary>
/// Checks that a file's extension is allowed and that its first bytes match it (spec 012 FR-003,
/// research R4). BCL only: magic bytes, and for OOXML the ZIP's parts. Never trusts the browser's
/// <c>Content-Type</c>.
/// </summary>
public static class FileTypeDetector
{
    private const int HeaderLength = 12;

    private static readonly byte[] Pdf = "%PDF-"u8.ToArray();
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Gif87 = "GIF87a"u8.ToArray();
    private static readonly byte[] Gif89 = "GIF89a"u8.ToArray();
    private static readonly byte[] Riff = "RIFF"u8.ToArray();
    private static readonly byte[] Webp = "WEBP"u8.ToArray();
    private static readonly byte[] Ole2 = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];
    private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04];

    /// <summary>
    /// The file's last extension, lower-case and without the dot, or null when it has none. Only the
    /// last one counts, so <c>report.pdf.exe</c> is <c>exe</c>.
    /// </summary>
    public static string? GetExtension(string fileName)
    {
        var dot = fileName.LastIndexOf('.');
        if (dot < 0 || dot == fileName.Length - 1)
        {
            return null;
        }

        return fileName[(dot + 1)..].ToLowerInvariant();
    }

    /// <summary>The canonical MIME type stored for an allowed extension (research R4).</summary>
    public static string? ContentTypeFor(string? extension) =>
        extension is not null && MaterialOptions.AllowedTypes.TryGetValue(extension, out var type) ? type : null;

    /// <summary>
    /// Checks <paramref name="content"/> against the extension of <paramref name="fileName"/>. The stream
    /// must be seekable; it is left at position 0.
    /// </summary>
    public static FileTypeCheck Check(Stream content, string fileName)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!content.CanSeek)
        {
            throw new ArgumentException("The stream must be seekable.", nameof(content));
        }

        var extension = GetExtension(fileName);
        if (ContentTypeFor(extension) is null)
        {
            return FileTypeCheck.ExtensionNotAllowed;
        }

        if (content.Length == 0)
        {
            return FileTypeCheck.EmptyFile;
        }

        try
        {
            return Matches(content, extension!) ? FileTypeCheck.Ok : FileTypeCheck.ContentMismatch;
        }
        finally
        {
            content.Position = 0;
        }
    }

    private static bool Matches(Stream content, string extension)
    {
        content.Position = 0;
        var header = new byte[HeaderLength];
        var read = content.ReadAtLeast(header, HeaderLength, throwOnEndOfStream: false);
        var bytes = header.AsSpan(0, read);

        return extension switch
        {
            "pdf" => bytes.StartsWith(Pdf),
            "png" => bytes.StartsWith(Png),
            "jpg" or "jpeg" => bytes.StartsWith(Jpeg),
            "gif" => bytes.StartsWith(Gif87) || bytes.StartsWith(Gif89),
            "webp" => bytes.Length >= 12 && bytes.StartsWith(Riff) && bytes[8..12].SequenceEqual(Webp),
            "doc" or "xls" or "ppt" => bytes.StartsWith(Ole2),
            "docx" => bytes.StartsWith(Zip) && IsOfficeOpenXml(content, "word/"),
            "xlsx" => bytes.StartsWith(Zip) && IsOfficeOpenXml(content, "xl/"),
            "pptx" => bytes.StartsWith(Zip) && IsOfficeOpenXml(content, "ppt/"),
            _ => false
        };
    }

    // An OOXML package has [Content_Types].xml and its main part under word/, xl/ or ppt/. A package with
    // vbaProject.bin carries macros and is refused whatever its name (research R4).
    private static bool IsOfficeOpenXml(Stream content, string mainFolder)
    {
        content.Position = 0;
        try
        {
            using var archive = new ZipArchive(content, ZipArchiveMode.Read, leaveOpen: true);
            var hasContentTypes = false;
            var hasMainPart = false;

            foreach (var entry in archive.Entries)
            {
                var name = entry.FullName.Replace('\\', '/');
                if (name.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                hasContentTypes |= name.Equals("[Content_Types].xml", StringComparison.OrdinalIgnoreCase);
                hasMainPart |= name.StartsWith(mainFolder, StringComparison.OrdinalIgnoreCase);
            }

            return hasContentTypes && hasMainPart;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }
}
