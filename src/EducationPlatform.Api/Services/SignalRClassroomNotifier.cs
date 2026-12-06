using EducationPlatform.Api.Hubs;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace EducationPlatform.Api.Services;

public sealed class SignalRClassroomNotifier(IHubContext<ClassroomHub> hubContext)
    : IClassroomNotifier
{
    public Task ClassroomClosedAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default) =>
        hubContext.Clients
            .Group($"classroom-{classroomId:N}")
            .SendAsync("ClassroomClosed", classroomId, cancellationToken);

    public Task RecordingStateChangedAsync(
        Guid classroomId,
        bool isRecording,
        CancellationToken cancellationToken = default) =>
        hubContext.Clients
            .Group($"classroom-{classroomId:N}")
            .SendAsync("RecordingStateChanged", new { isRecording }, cancellationToken);

    public Task SharedMaterialUpdatedAsync(
        Guid classroomId,
        Guid materialId,
        string scanStatus,
        CancellationToken cancellationToken = default) =>
        hubContext.Clients
            .Group($"classroom-{classroomId:N}")
            .SendAsync("SharedMaterialUpdated", new { materialId, scanStatus }, cancellationToken);
}
