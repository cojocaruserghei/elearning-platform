using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetCourseSessions;

public sealed class GetCourseSessionsQueryHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository courseSessionRepository,
    IEnrollmentRepository enrollmentRepository)
    : IRequestHandler<GetCourseSessionsQuery, GetCourseSessionsResult>
{
    public async Task<GetCourseSessionsResult> Handle(
        GetCourseSessionsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return GetCourseSessionsResult.Failure(
                GetCourseSessionsError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return GetCourseSessionsResult.Failure(
                GetCourseSessionsError.CourseNotFound);
        }

        var userId = currentUser.UserId.Value;

        if (currentUser.IsInRole("Admin"))
        {
            return await GetSessionsAsync(request.CourseId, cancellationToken);
        }

        if (currentUser.IsInRole("Teacher"))
        {
            if (course.TeacherId != userId)
            {
                return GetCourseSessionsResult.Failure(
                    GetCourseSessionsError.Forbidden);
            }

            return await GetSessionsAsync(request.CourseId, cancellationToken);
        }

        if (currentUser.IsInRole("Student"))
        {
            var enrollment = await enrollmentRepository
                .GetByCourseAndStudentAsync(
                    request.CourseId,
                    userId,
                    cancellationToken);

            if (enrollment is null ||
                enrollment.Status != EnrollmentStatus.Active)
            {
                return GetCourseSessionsResult.Failure(
                    GetCourseSessionsError.Forbidden);
            }

            return await GetSessionsAsync(request.CourseId, cancellationToken);
        }

        return GetCourseSessionsResult.Failure(
            GetCourseSessionsError.Forbidden);
    }

    private async Task<GetCourseSessionsResult> GetSessionsAsync(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var sessions = await courseSessionRepository.GetByCourseAsync(
            courseId,
            cancellationToken);

        // 017: Join session and View chat need the classroom of each started session.
        var classrooms = await courseSessionRepository.GetClassroomSummariesAsync(
            courseId,
            cancellationToken);

        return GetCourseSessionsResult.Success(
            sessions,
            classrooms.ToDictionary(summary => summary.SessionId));
    }
}
