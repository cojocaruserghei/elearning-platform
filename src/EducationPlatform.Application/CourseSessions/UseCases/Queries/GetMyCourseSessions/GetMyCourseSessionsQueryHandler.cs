using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.Interfaces;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;

/// <summary>
/// Admins see every session. Everyone else sees the sessions of the courses they teach (Teacher role) and of
/// the courses they are actively enrolled in (Student role), each session once (010 research R2).
/// </summary>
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
            request.Statuses?.Distinct().ToList() ?? []);

        IReadOnlyList<CourseSessionWithCourse> sessions;

        if (currentUser.IsInRole("Admin"))
        {
            sessions = await courseSessionRepository
                .GetAllWithCoursesAsync(range, cancellationToken);
        }
        else
        {
            var includeTaught = currentUser.IsInRole("Teacher");
            var includeEnrolled = currentUser.IsInRole("Student");

            if (!includeTaught && !includeEnrolled)
            {
                return GetMyCourseSessionsResult.Failure(
                    GetMyCourseSessionsError.Forbidden);
            }

            sessions = await courseSessionRepository.GetForUserWithCoursesAsync(
                userId,
                includeTaught,
                includeEnrolled,
                range,
                cancellationToken);
        }

        return GetMyCourseSessionsResult.Success(
            sessions
                .Select(item => new MyCourseSession(item, item.TeacherId == userId))
                .ToList());
    }
}
