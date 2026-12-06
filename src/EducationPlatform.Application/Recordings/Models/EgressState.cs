namespace EducationPlatform.Application.Recordings.Models;

/// <summary>LiveKit's egress status, without the SDK type (contracts/livekit-webhook.md).</summary>
public enum EgressState
{
    Unknown,
    Starting,
    Active,
    Ending,
    Complete,
    Failed,
    Aborted,
    LimitReached
}
