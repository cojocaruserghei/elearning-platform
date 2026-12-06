using EducationPlatform.Application.Courses.Services;
using EducationPlatform.Application.Recordings.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetCourseRecordings;

/// <summary>The course's recordings, newest first, without Deleted ones (spec 013 US2, research R10).</summary>
public sealed class GetCourseRecordingsQueryHandler(
    CourseContentAccess contentAccess,
    ISessionRecordingRepository recordings)
    : IRequestHandler<GetCourseRecordingsQuery, GetCourseRecordingsResult>
{
    public async Task<GetCourseRecordingsResult> Handle(GetCourseRecordingsQuery request, CancellationToken cancellationToken)
    {
        var access = await contentAccess.ForReadAsync(request.CourseId, cancellationToken);
        if (!access.Succeeded)
        {
            return GetCourseRecordingsResult.Failure(GetCourseRecordingsError.NotFound);
        }

        return GetCourseRecordingsResult.Success(await recordings.ListByCourseAsync(request.CourseId, cancellationToken));
    }
}
