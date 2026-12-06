namespace EducationPlatform.Infrastructure.Recordings;

/// <summary>The <c>Recordings</c> section (spec 013 data-model.md "Settings", docs/session-recordings.md).</summary>
public sealed class RecordingSettings
{
    public const string SectionName = "Recordings";

    /// <summary>
    /// The published Development key's secret ("DEVELOPMENT ONLY recording playback key"). Public on purpose
    /// and refused in every other environment, as for the unsubscribe key (011).
    /// </summary>
    public const string DevelopmentSecret = "REVWRUxPUE1FTlQgT05MWSByZWNvcmRpbmcgcGxheWJhY2sga2V5";

    /// <summary>Required. The layout page as egress sees it (research R6).</summary>
    public string? LayoutUrl { get; set; }

    /// <summary>The S3 endpoint as egress sees it. Defaults to <c>Storage:S3:ServiceUrl</c>.</summary>
    public string? EgressStorageEndpoint { get; set; }

    /// <summary>1-10 (FR-005).</summary>
    public int PlaybackLinkMinutes { get; set; } = 10;

    public PlaybackSettings Playback { get; set; } = new();
}

public sealed class PlaybackSettings
{
    /// <summary>Signing keys for playback tokens; the first signs, every key verifies (research R7).</summary>
    public List<PlaybackKey> Keys { get; set; } = [];
}

public sealed class PlaybackKey
{
    public const int MinSecretBytes = 32;

    /// <summary>1-255, unique.</summary>
    public int Id { get; set; }

    /// <summary>Base64 of at least 32 bytes. Secret store only outside Development.</summary>
    public string? Secret { get; set; }
}
