namespace EducationPlatform.Domain.Enums;

/// <summary>Where a session recording is (spec 013 BR-001). Stored as <c>int</c>.</summary>
public enum RecordingStatus
{
    /// <summary>Egress is recording the room.</summary>
    Recording = 0,

    /// <summary>Recording stopped; egress is finishing the upload.</summary>
    Processing = 1,

    /// <summary>The HLS playlist is in storage and can be watched.</summary>
    Ready = 2,

    /// <summary>Recording could not start, or egress failed.</summary>
    Failed = 3,

    /// <summary>An Admin deleted it; its files are removed in the background.</summary>
    Deleted = 4
}
