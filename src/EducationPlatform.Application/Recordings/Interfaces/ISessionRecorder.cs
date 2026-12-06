using EducationPlatform.Application.Recordings.Models;

namespace EducationPlatform.Application.Recordings.Interfaces;

/// <summary>Records a classroom's LiveKit room with egress (spec 013 FR-001, research R1).</summary>
public interface ISessionRecorder
{
    /// <summary>
    /// Creates the room when missing and starts a room composite egress into the request's prefix. Returns
    /// the egress ID. Throws when LiveKit or egress refuses.
    /// </summary>
    Task<string> StartAsync(RecordingStartRequest request, CancellationToken cancellationToken);

    /// <summary>Stops the egress. False when LiveKit no longer knows it or it has already ended.</summary>
    Task<bool> StopAsync(string egressId, CancellationToken cancellationToken);

    /// <summary>The egress as LiveKit sees it now, or null when LiveKit no longer knows it (the sweep, research R4).</summary>
    Task<LiveKitEgressEvent?> GetStatusAsync(string egressId, CancellationToken cancellationToken);
}
