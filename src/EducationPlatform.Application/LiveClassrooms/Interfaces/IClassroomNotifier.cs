namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

/// <summary>
/// Tells the clients connected to a classroom about changes made by a use case (003 FR-007).
/// </summary>
public interface IClassroomNotifier
{
    Task ClassroomClosedAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default);

    /// <summary>A recording of the classroom started or stopped (spec 013 research R13).</summary>
    Task RecordingStateChangedAsync(
        Guid classroomId,
        bool isRecording,
        CancellationToken cancellationToken = default);
}
