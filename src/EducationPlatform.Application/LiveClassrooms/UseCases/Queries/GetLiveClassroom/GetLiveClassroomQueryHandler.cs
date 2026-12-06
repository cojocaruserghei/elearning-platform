using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.Recordings.Interfaces;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;

/// <summary>Any status: a closed classroom can still be read (004 FR-015).</summary>
public sealed class GetLiveClassroomQueryHandler(
    IClassroomAccessService accessService,
    ISessionRecordingRepository recordings)
    : IRequestHandler<GetLiveClassroomQuery, GetLiveClassroomResult>
{
    public async Task<GetLiveClassroomResult> Handle(
        GetLiveClassroomQuery request,
        CancellationToken cancellationToken)
    {
        var accessResult = await accessService.CheckAsync(request.ClassroomId, cancellationToken);

        if (!accessResult.Succeeded)
        {
            return GetLiveClassroomResult.Failure(
                accessResult.Error == ClassroomAccessError.NotFound
                    ? GetLiveClassroomError.NotFound
                    : GetLiveClassroomError.Forbidden);
        }

        var access = accessResult.Access!;

        // 013 research R13: true only while the session has a Recording row.
        var isRecording = await recordings.IsRecordingAsync(access.Session.Id, cancellationToken);

        return GetLiveClassroomResult.Success(
            access.Classroom,
            access.Session,
            access.Course.Title,
            access.IsModerator,
            isRecording,
            // 017: an Admin who doesn't teach the course watches through 016's screen instead.
            isCourseTeacher: access.Course.TeacherId == access.UserId);
    }
}
