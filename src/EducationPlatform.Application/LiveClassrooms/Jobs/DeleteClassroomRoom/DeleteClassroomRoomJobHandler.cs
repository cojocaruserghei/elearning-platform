using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.LiveClassrooms.Interfaces;

namespace EducationPlatform.Application.LiveClassrooms.Jobs.DeleteClassroomRoom;

/// <summary>
/// Runs after a classroom closes: deletes the LiveKit room and sweeps the classroom's Redis state
/// (presence, raised hands, blocks and media grants, 004 Gap 6). Idempotent: deleting a missing room and
/// clearing empty state both succeed, so a re-run is safe. An error is not caught, so the job is retried.
/// </summary>
public sealed class DeleteClassroomRoomJobHandler(
    ILiveKitRoomService liveKitRoomService,
    IClassroomPresenceStore classroomPresenceStore,
    IClassroomHandRaiseStore classroomHandRaiseStore,
    IClassroomBlockStore classroomBlockStore,
    IClassroomMediaGrantStore classroomMediaGrantStore)
    : IJobHandler<DeleteClassroomRoomJob>
{
    public async Task HandleAsync(
        DeleteClassroomRoomJob job,
        CancellationToken cancellationToken)
    {
        await liveKitRoomService.DeleteRoomAsync(job.ClassroomId, cancellationToken);
        await classroomPresenceStore.ClearAsync(job.ClassroomId, cancellationToken);
        await classroomHandRaiseStore.ClearAsync(job.ClassroomId, cancellationToken);
        await classroomBlockStore.ClearAsync(job.ClassroomId, cancellationToken);
        await classroomMediaGrantStore.ClearAsync(job.ClassroomId, cancellationToken);
    }
}
