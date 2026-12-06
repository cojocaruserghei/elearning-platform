using System.Text;

namespace EducationPlatform.Infrastructure.Storage;

/// <summary>
/// <c>Content-Disposition: attachment</c> with an ASCII fallback name and the RFC 6266 <c>filename*</c>
/// form (spec 012 research R9).
/// </summary>
public static class ContentDispositions
{
    public static string Attachment(string fileName)
    {
        var fallback = new StringBuilder(fileName.Length);
        foreach (var c in fileName)
        {
            fallback.Append(c is >= ' ' and <= '~' and not '"' and not '\\' and not ';' ? c : '_');
        }

        return $"attachment; filename=\"{fallback}\"; filename*=UTF-8''{Uri.EscapeDataString(fileName)}";
    }
}
