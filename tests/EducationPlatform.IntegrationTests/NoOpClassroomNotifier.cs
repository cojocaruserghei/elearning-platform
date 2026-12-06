using EducationPlatform.Application.LiveClassrooms.Interfaces;

namespace EducationPlatform.IntegrationTests;

/// <summary>For handlers built by hand in tests that have no hub to tell.</summary>
internal sealed class NoOpClassroomNotifier : IClassroomNotifier
{
    public Task ClassroomClosedAsync(Guid classroomId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task RecordingStateChangedAsync(Guid classroomId, bool isRecording, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task SharedMaterialUpdatedAsync(
        Guid classroomId,
        Guid materialId,
        string scanStatus,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
