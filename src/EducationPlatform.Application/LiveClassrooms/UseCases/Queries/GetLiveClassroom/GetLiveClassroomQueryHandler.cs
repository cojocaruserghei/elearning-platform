using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;

public sealed class GetLiveClassroomQueryHandler(
    ICurrentUser currentUser,
    ILiveClassroomRepository classroomRepository,
    ICourseSessionRepository courseSessionRepository,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository)
    : IRequestHandler<GetLiveClassroomQuery, GetLiveClassroomResult>
{
    public async Task<GetLiveClassroomResult> Handle(
        GetLiveClassroomQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return GetLiveClassroomResult.Failure(
                GetLiveClassroomError.Forbidden);
        }

        var classroom = await classroomRepository.GetByIdAsync(
            request.ClassroomId,
            cancellationToken);

        if (classroom is null)
        {
            return GetLiveClassroomResult.Failure(
                GetLiveClassroomError.NotFound);
        }

        var session = await courseSessionRepository.GetByIdAsync(
            classroom.CourseSessionId,
            cancellationToken);

        if (session is null)
        {
            return GetLiveClassroomResult.Failure(
                GetLiveClassroomError.NotFound);
        }

        var course = await courseRepository.GetByIdAsync(
            session.CourseId,
            cancellationToken);

        if (course is null)
        {
            return GetLiveClassroomResult.Failure(
                GetLiveClassroomError.NotFound);
        }

        var userId = currentUser.UserId.Value;

        if (currentUser.IsInRole("Admin"))
        {
            return GetLiveClassroomResult.Success(
                classroom, session, course.Title);
        }

        if (currentUser.IsInRole("Teacher"))
        {
            if (course.TeacherId != userId)
            {
                return GetLiveClassroomResult.Failure(
                    GetLiveClassroomError.Forbidden);
            }

            return GetLiveClassroomResult.Success(
                classroom, session, course.Title);
        }

        if (currentUser.IsInRole("Student"))
        {
            var enrollment = await enrollmentRepository
                .GetByCourseAndStudentAsync(
                    course.Id,
                    userId,
                    cancellationToken);

            if (enrollment is null ||
                enrollment.Status != EnrollmentStatus.Active)
            {
                return GetLiveClassroomResult.Failure(
                    GetLiveClassroomError.Forbidden);
            }

            return GetLiveClassroomResult.Success(
                classroom, session, course.Title);
        }

        return GetLiveClassroomResult.Failure(
            GetLiveClassroomError.Forbidden);
    }
}
