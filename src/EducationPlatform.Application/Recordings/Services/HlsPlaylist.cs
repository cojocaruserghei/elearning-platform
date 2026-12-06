using System.Globalization;

namespace EducationPlatform.Application.Recordings.Services;

/// <summary>Reads the parts of an HLS media playlist the API needs (research R7, R9).</summary>
public static class HlsPlaylist
{
    public const string ProgramDateTimeTag = "#EXT-X-PROGRAM-DATE-TIME:";

    /// <summary>The first <c>#EXT-X-PROGRAM-DATE-TIME</c>: the wall-clock time of the first frame.</summary>
    public static DateTimeOffset? FirstProgramDateTime(TextReader reader)
    {
        while (reader.ReadLine() is { } line)
        {
            if (TryReadProgramDateTime(line, out var value))
            {
                return value;
            }

            // Segments come after the first date tag, so a URI line before one means there is none.
            if (line.Length > 0 && !line.StartsWith('#'))
            {
                return null;
            }
        }

        return null;
    }

    public static bool TryReadProgramDateTime(string line, out DateTimeOffset value)
    {
        value = default;
        return line.StartsWith(ProgramDateTimeTag, StringComparison.Ordinal) &&
               DateTimeOffset.TryParse(
                   line.AsSpan(ProgramDateTimeTag.Length).Trim(),
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                   out value);
    }
}
