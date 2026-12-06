using System.IO.Compression;
using System.Text;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

/// <summary>Small byte samples with the signatures of research R4.</summary>
internal static class FileSamples
{
    public static byte[] Pdf() => Pad("%PDF-1.7\n"u8.ToArray());

    public static byte[] Png() => Pad([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

    public static byte[] Jpeg() => Pad([0xFF, 0xD8, 0xFF, 0xE0]);

    public static byte[] Gif() => Pad("GIF89a"u8.ToArray());

    public static byte[] Webp() => Pad([.. "RIFF"u8.ToArray(), 0x24, 0, 0, 0, .. "WEBPVP8 "u8.ToArray()]);

    public static byte[] Ole2() => Pad([0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1]);

    public static byte[] Exe() => Pad("MZ\u0090\0"u8.ToArray());

    /// <summary>A ZIP shaped like an Office Open XML package with its main part in <paramref name="mainFolder"/>.</summary>
    public static byte[] Ooxml(string mainFolder, bool withMacros = false, bool withContentTypes = true)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            if (withContentTypes)
            {
                Add(archive, "[Content_Types].xml", "<Types/>");
            }

            Add(archive, "_rels/.rels", "<Relationships/>");
            Add(archive, $"{mainFolder}main.xml", "<main/>");
            if (withMacros)
            {
                Add(archive, $"{mainFolder}vbaProject.bin", "macro");
            }
        }

        return buffer.ToArray();
    }

    /// <summary>A plain ZIP with no Office parts.</summary>
    public static byte[] Zip()
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(archive, "readme.txt", "hello");
        }

        return buffer.ToArray();
    }

    private static void Add(ZipArchive archive, string name, string content)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open(), Encoding.UTF8);
        writer.Write(content);
    }

    private static byte[] Pad(byte[] header) => [.. header, .. new byte[64]];
}
