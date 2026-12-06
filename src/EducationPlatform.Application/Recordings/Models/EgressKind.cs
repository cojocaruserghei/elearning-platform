namespace EducationPlatform.Application.Recordings.Models;

/// <summary>Which LiveKit webhook an egress event came from.</summary>
public enum EgressKind
{
    /// <summary>Not an egress event (room, participant, track events).</summary>
    Other,
    Started,
    Updated,
    Ended,

    /// <summary>Read back from LiveKit by the sweep, not pushed by a webhook.</summary>
    Status
}
