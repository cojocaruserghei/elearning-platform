using EducationPlatform.Application.LiveClassrooms.Interfaces;

namespace EducationPlatform.Api.Hubs;

/// <summary>Closes this instance's connections of a participant removed on any instance (004 FR-011a).</summary>
public sealed class ClassroomEvictionListener(
    IClassroomEvictionChannel evictionChannel,
    ClassroomConnectionRegistry connectionRegistry)
    : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        evictionChannel.SubscribeAsync(
            (classroomId, participantId) =>
            {
                connectionRegistry.Abort(classroomId, participantId);
                return Task.CompletedTask;
            },
            cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
