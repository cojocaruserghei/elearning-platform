namespace EducationPlatform.Application.Recordings.Services;

/// <summary>
/// What the recording use cases need from the <c>Recordings</c> settings (spec 013 data-model.md
/// "Settings"). Infrastructure binds and validates the section and registers this.
/// </summary>
public sealed class RecordingOptions
{
    /// <summary>FR-005: signed links live at most 10 minutes.</summary>
    public const int MaxPlaybackLinkMinutes = 10;

    /// <summary>The chat replay is capped at this many messages per session (plan.md Scale).</summary>
    public const int MaxChatMessages = 10_000;

    /// <summary>The HLS playlist's content type.</summary>
    public const string PlaylistContentType = "application/vnd.apple.mpegurl";

    /// <summary>The content type of the MPEG-TS segments egress writes.</summary>
    public const string SegmentContentType = "video/mp2t";

    /// <summary>How long a playback link and its segment links work (<c>Recordings:PlaybackLinkMinutes</c>).</summary>
    public TimeSpan PlaybackLinkLifetime { get; init; } = TimeSpan.FromMinutes(MaxPlaybackLinkMinutes);
}
