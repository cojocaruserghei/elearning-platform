using EducationPlatform.Application.Recordings.Models;
using Livekit.Server.Sdk.Dotnet;

namespace EducationPlatform.Infrastructure.LiveKit;

/// <summary>Maps the SDK's <see cref="EgressInfo"/> to the Application's <see cref="LiveKitEgressEvent"/>.</summary>
internal static class LiveKitEgressMapping
{
    public static LiveKitEgressEvent ToEvent(EgressInfo info, EgressKind kind)
    {
        var segments = info.SegmentResults.Count > 0 ? info.SegmentResults[0] : null;

        return new LiveKitEgressEvent(
            kind,
            info.EgressId,
            ToState(info.Status),
            FromNanoseconds(info.StartedAt),
            FromNanoseconds(info.EndedAt),
            string.IsNullOrEmpty(segments?.PlaylistName) ? null : segments.PlaylistName,
            segments is null || segments.Duration <= 0 ? null : segments.Duration,
            segments is null || segments.Size <= 0 ? null : segments.Size,
            segments?.SegmentCount ?? 0,
            string.IsNullOrEmpty(info.Error) ? null : info.Error);
    }

    public static EgressKind ToKind(string? eventName) => eventName switch
    {
        "egress_started" => EgressKind.Started,
        "egress_updated" => EgressKind.Updated,
        "egress_ended" => EgressKind.Ended,
        _ => EgressKind.Other
    };

    private static EgressState ToState(EgressStatus status) => status switch
    {
        EgressStatus.EgressStarting => EgressState.Starting,
        EgressStatus.EgressActive => EgressState.Active,
        EgressStatus.EgressEnding => EgressState.Ending,
        EgressStatus.EgressComplete => EgressState.Complete,
        EgressStatus.EgressFailed => EgressState.Failed,
        EgressStatus.EgressAborted => EgressState.Aborted,
        EgressStatus.EgressLimitReached => EgressState.LimitReached,
        _ => EgressState.Unknown
    };

    private static DateTimeOffset? FromNanoseconds(long nanoseconds) =>
        nanoseconds <= 0
            ? null
            : DateTimeOffset.UnixEpoch.AddTicks(nanoseconds / 100);
}
