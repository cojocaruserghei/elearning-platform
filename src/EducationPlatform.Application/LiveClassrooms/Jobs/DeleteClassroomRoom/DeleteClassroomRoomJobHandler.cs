using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.LiveClassrooms.Interfaces;

namespace EducationPlatform.Application.LiveClassrooms.Jobs.DeleteClassroomRoom;

/// <summary>
/// Idempotent: deleting a missing room and clearing empty presence both succeed, so a re-run is safe.
/// A LiveKit error is not caught, so the job is retried.
/// </summary>
public sealed class DeleteClassroomRoomJobHandler(
    ILiveKitRoomService liveKitRoomService,
    IClassroomPresenceStore classroomPresenceStore)
    : IJobHandler<DeleteClassroomRoomJob>
{
    public async Task HandleAsync(
        DeleteClassroomRoomJob job,
        CancellationToken cancellationToken)
    {
        await liveKitRoomService.DeleteRoomAsync(
            job.ClassroomId,
            cancellationToken);

        await classroomPresenceStore.ClearAsync(
            job.ClassroomId,
            cancellationToken);
    }
}
