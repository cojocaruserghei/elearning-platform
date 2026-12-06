using System.Text;
using EducationPlatform.Application.Common.Interfaces;

namespace EducationPlatform.Application.Recordings.Services;

/// <summary>
/// Rewrites a stored HLS media playlist for one viewer (research R7): every segment line becomes a signed
/// storage URL for <c>prefix + name</c>; tags stay as they are and in order. Segment names are relative
/// file names written by egress; anything else (an absolute URI, a path, "..") refuses the playlist.
/// </summary>
public sealed class PlaylistRewriter(IFileStorage storage)
{
    /// <summary>The longest playlist read: 4 hours of 6-second segments is far less.</summary>
    public const int MaxPlaylistChars = 2 * 1024 * 1024;

    /// <summary>The rewritten playlist, or null when a segment line isn't a plain file name.</summary>
    public PlaylistRewrite? Rewrite(TextReader playlist, string prefix, TimeSpan lifetime)
    {
        ArgumentNullException.ThrowIfNull(playlist);
        ArgumentException.ThrowIfNullOrEmpty(prefix);

        var output = new StringBuilder();
        DateTimeOffset? firstProgramDateTime = null;
        var segmentSeen = false;

        while (playlist.ReadLine() is { } rawLine)
        {
            var line = rawLine.TrimEnd();
            if (output.Length > MaxPlaylistChars)
            {
                return null;
            }

            if (line.Length == 0 || line.StartsWith('#'))
            {
                if (!segmentSeen && firstProgramDateTime is null && HlsPlaylist.TryReadProgramDateTime(line, out var value))
                {
                    firstProgramDateTime = value;
                }

                output.Append(line).Append('\n');
                continue;
            }

            if (!IsPlainFileName(line))
            {
                return null;
            }

            segmentSeen = true;
            var link = storage.GetStreamUrl(prefix + line, RecordingOptions.SegmentContentType, lifetime);
            output.Append(link.Url.AbsoluteUri).Append('\n');
        }

        return new PlaylistRewrite(output.ToString(), firstProgramDateTime);
    }

    private static bool IsPlainFileName(string line) =>
        !line.Contains('/', StringComparison.Ordinal) &&
        !line.Contains('\\', StringComparison.Ordinal) &&
        !line.Contains(':', StringComparison.Ordinal) &&
        !line.Contains('?', StringComparison.Ordinal) &&
        !line.Contains("..", StringComparison.Ordinal);
}

/// <summary>The rewritten playlist and its first segment's <c>#EXT-X-PROGRAM-DATE-TIME</c>, if any.</summary>
public sealed record PlaylistRewrite(string Content, DateTimeOffset? FirstProgramDateTime);
