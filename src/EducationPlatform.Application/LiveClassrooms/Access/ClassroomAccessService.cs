using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.LiveClassrooms.Access;

/// <summary>
/// 004 FR-002: admins and the course's teacher moderate; actively enrolled students take part. A teacher
/// of another course is refused even when they also have the Student role.
/// </summary>
public sealed class ClassroomAccessService(
    ICurrentUser currentUser,
    ILiveClassroomRepository classroomRepository,
    ICourseSessionRepository courseSessionRepository,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository)
    : IClassroomAccessService
{
    public async Task<ClassroomAccessResult> CheckAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
        {
            return ClassroomAccessResult.Failure(ClassroomAccessError.Forbidden);
        }

        var classroom = await classroomRepository.GetByIdAsync(classroomId, cancellationToken);

        if (classroom is null)
        {
            return ClassroomAccessResult.Failure(ClassroomAccessError.NotFound);
        }

        var session = await courseSessionRepository.GetByIdAsync(classroom.CourseSessionId, cancellationToken);

        if (session is null)
        {
            return ClassroomAccessResult.Failure(ClassroomAccessError.NotFound);
        }

        var course = await courseRepository.GetByIdAsync(session.CourseId, cancellationToken);

        if (course is null)
        {
            return ClassroomAccessResult.Failure(ClassroomAccessError.NotFound);
        }

        if (currentUser.IsInRole("Admin"))
        {
            return Allow(isModerator: true);
        }

        if (currentUser.IsInRole("Teacher"))
        {
            return course.TeacherId == userId
                ? Allow(isModerator: true)
                : ClassroomAccessResult.Failure(ClassroomAccessError.Forbidden);
        }

        if (currentUser.IsInRole("Student"))
        {
            var enrollment = await enrollmentRepository.GetByCourseAndStudentAsync(
                course.Id,
                userId,
                cancellationToken);

            return enrollment?.Status == EnrollmentStatus.Active
                ? Allow(isModerator: false)
                : ClassroomAccessResult.Failure(ClassroomAccessError.Forbidden);
        }

        return ClassroomAccessResult.Failure(ClassroomAccessError.Forbidden);

        ClassroomAccessResult Allow(bool isModerator) =>
            ClassroomAccessResult.Success(new ClassroomAccess(classroom, session, course, userId, isModerator));
    }
}
