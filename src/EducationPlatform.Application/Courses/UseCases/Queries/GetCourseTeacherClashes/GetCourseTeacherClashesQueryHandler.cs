using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherClashes;

/// <summary>
/// Admin-only, read-only (027 research R8): the warning shown before confirming a teacher change. It never blocks
/// the change.
/// </summary>
public sealed class GetCourseTeacherClashesQueryHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository sessionRepository,
    ITeacherValidator teacherValidator,
    TimeProvider timeProvider)
    : IRequestHandler<GetCourseTeacherClashesQuery, GetCourseTeacherClashesResult>
{
    public async Task<GetCourseTeacherClashesResult> Handle(
        GetCourseTeacherClashesQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || !currentUser.IsInRole("Admin"))
        {
            return GetCourseTeacherClashesResult.Failure(GetCourseTeacherClashesError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(request.CourseId, cancellationToken);

        if (course is null)
        {
            return GetCourseTeacherClashesResult.Failure(GetCourseTeacherClashesError.NotFound);
        }

        if (!await teacherValidator.IsActiveTeacherAsync(request.TeacherId, cancellationToken))
        {
            return GetCourseTeacherClashesResult.Failure(GetCourseTeacherClashesError.InvalidTeacher);
        }

        var clashes = await sessionRepository.GetTeacherClashesAsync(
            course.Id,
            request.TeacherId,
            timeProvider.GetUtcNow(),
            cancellationToken);

        return GetCourseTeacherClashesResult.Success(clashes);
    }
}
