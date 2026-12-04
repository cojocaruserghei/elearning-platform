using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.LiveClassrooms.Jobs.DeleteClassroomRoom;

/// <summary>
/// Deletes a closed classroom's LiveKit room and its presence data (spec 004 FR-014).
/// IDs only: the payload is stored in the job storage.
/// </summary>
public sealed record DeleteClassroomRoomJob(Guid ClassroomId) : IJob;
