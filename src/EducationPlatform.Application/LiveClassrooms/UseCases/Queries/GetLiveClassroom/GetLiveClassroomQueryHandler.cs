using EducationPlatform.Application.LiveClassrooms.Access;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;

/// <summary>Any status: a closed classroom can still be read (004 FR-015).</summary>
public sealed class GetLiveClassroomQueryHandler(
    IClassroomAccessService accessService)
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

        return GetLiveClassroomResult.Success(
            access.Classroom,
            access.Session,
            access.Course.Title,
            access.IsModerator);
    }
}
