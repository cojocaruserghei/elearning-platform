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

    /// <summary>A document shared in the classroom got its scan result (017 research R4).</summary>
    Task SharedMaterialUpdatedAsync(
        Guid classroomId,
        Guid materialId,
        string scanStatus,
        CancellationToken cancellationToken = default);
}
