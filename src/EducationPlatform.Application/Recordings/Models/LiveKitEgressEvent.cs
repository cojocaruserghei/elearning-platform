namespace EducationPlatform.Application.Recordings.Models;

/// <summary>
/// The parts of LiveKit's <c>EgressInfo</c> the API uses (data-model.md "New Application interfaces"). The
/// SDK types stay in Infrastructure. <paramref name="PlaylistName"/> is the playlist's key in the bucket.
/// </summary>
public sealed record LiveKitEgressEvent(
    EgressKind Kind,
    string EgressId,
    EgressState Status,
    DateTimeOffset? StartedAt = null,
    DateTimeOffset? EndedAt = null,
    string? PlaylistName = null,
    long? DurationNanoseconds = null,
    long? SizeBytes = null,
    long SegmentCount = 0,
    string? Error = null)
{
    /// <summary>A verified webhook that isn't about an egress.</summary>
    public static LiveKitEgressEvent NotEgress { get; } = new(EgressKind.Other, string.Empty, EgressState.Unknown);

    /// <summary>The egress has stopped for good (complete, failed, aborted or limit reached).</summary>
    public bool HasEnded => Status is EgressState.Complete or EgressState.Failed or EgressState.Aborted or EgressState.LimitReached;
}
