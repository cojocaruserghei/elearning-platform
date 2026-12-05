using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.Interfaces;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;

public sealed class GetMyCourseSessionsQueryHandler(
    ICurrentUser currentUser,
    ICourseSessionRepository courseSessionRepository)
    : IRequestHandler<GetMyCourseSessionsQuery, GetMyCourseSessionsResult>
{
    public async Task<GetMyCourseSessionsResult> Handle(
        GetMyCourseSessionsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return GetMyCourseSessionsResult.Failure(
                GetMyCourseSessionsError.Forbidden);
        }

        var userId = currentUser.UserId.Value;

        // The validator guarantees both bounds.
        var range = new CourseSessionRange(
            request.From!.Value,
            request.To!.Value,
            request.Status);

        if (currentUser.IsInRole("Admin"))
        {
            var sessions = await courseSessionRepository
                .GetAllWithCoursesAsync(range, cancellationToken);

            return GetMyCourseSessionsResult.Success(sessions);
        }

        if (currentUser.IsInRole("Teacher"))
        {
            var sessions = await courseSessionRepository
                .GetByTeacherWithCoursesAsync(userId, range, cancellationToken);

            return GetMyCourseSessionsResult.Success(sessions);
        }

        if (currentUser.IsInRole("Student"))
        {
            var sessions = await courseSessionRepository
                .GetByStudentWithCoursesAsync(userId, range, cancellationToken);

            return GetMyCourseSessionsResult.Success(sessions);
        }

        return GetMyCourseSessionsResult.Failure(
            GetMyCourseSessionsError.Forbidden);
    }
}
