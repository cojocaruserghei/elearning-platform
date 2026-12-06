using EducationPlatform.Application.LiveClassrooms.Interfaces;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.LiveClassrooms.Services;

/// <summary>
/// For each Open classroom of the course: closes the student's hub connections on every instance and
/// removes them from the LiveKit room ("not in the room" counts as removed). It runs after the enrollment
/// change is saved, so a failure here is logged and never undoes or fails that change; the hub and the
/// join call already refuse the student from then on.
/// </summary>
public sealed class CourseClassroomEvictor(
    ILiveClassroomRepository liveClassroomRepository,
    IClassroomEvictionChannel evictionChannel,
    ILiveKitRoomService liveKitRoomService,
    ILogger<CourseClassroomEvictor> logger)
    : ICourseClassroomEvictor
{
    public async Task EvictStudentAsync(
        Guid courseId,
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        var classrooms = await liveClassroomRepository.GetOpenByCourseIdAsync(courseId, cancellationToken);

        foreach (var classroom in classrooms)
        {
            try
            {
                await evictionChannel.PublishAsync(classroom.Id, studentId, cancellationToken);
                await liveKitRoomService.RemoveParticipantAsync(classroom.Id, studentId, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(
                    exception,
                    "Could not evict participant {ParticipantId} from classroom {ClassroomId}.",
                    studentId,
                    classroom.Id);
            }
        }
    }
}
