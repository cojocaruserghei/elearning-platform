using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.JoinLiveClassroom;

public sealed class JoinLiveClassroomCommandHandler(
    ICurrentUser currentUser,
    ILiveClassroomRepository classroomRepository,
    ICourseSessionRepository courseSessionRepository,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository,
    IUserProfileRepository userProfileRepository,
    IClassroomConnectionTokenProvider tokenProvider)
    : IRequestHandler<JoinLiveClassroomCommand, JoinLiveClassroomResult>
{
    public async Task<JoinLiveClassroomResult> Handle(
        JoinLiveClassroomCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return JoinLiveClassroomResult.Failure(
                JoinLiveClassroomError.Forbidden);
        }

        var classroom = await classroomRepository.GetByIdAsync(
            request.ClassroomId,
            cancellationToken);

        if (classroom is null)
        {
            return JoinLiveClassroomResult.Failure(
                JoinLiveClassroomError.NotFound);
        }

        if (classroom.Status != LiveClassroomStatus.Open)
        {
            return JoinLiveClassroomResult.Failure(
                JoinLiveClassroomError.ClassroomClosed);
        }

        var session = await courseSessionRepository.GetByIdAsync(
            classroom.CourseSessionId,
            cancellationToken);

        if (session is null)
        {
            return JoinLiveClassroomResult.Failure(
                JoinLiveClassroomError.NotFound);
        }

        var course = await courseRepository.GetByIdAsync(
            session.CourseId,
            cancellationToken);

        if (course is null)
        {
            return JoinLiveClassroomResult.Failure(
                JoinLiveClassroomError.NotFound);
        }

        var userId = currentUser.UserId.Value;

        var isAdmin = currentUser.IsInRole("Admin");
        var isTeacher = currentUser.IsInRole("Teacher");
        var isStudent = currentUser.IsInRole("Student");

        var isModerator = isAdmin ||
                          (isTeacher && course.TeacherId == userId);

        if (!isAdmin && isTeacher && course.TeacherId != userId)
        {
            return JoinLiveClassroomResult.Failure(
                JoinLiveClassroomError.Forbidden);
        }

        if (!isAdmin && !isTeacher && isStudent)
        {
            var enrollment = await enrollmentRepository
                .GetByCourseAndStudentAsync(
                    course.Id,
                    userId,
                    cancellationToken);

            if (enrollment is null ||
                enrollment.Status != EnrollmentStatus.Active)
            {
                return JoinLiveClassroomResult.Failure(
                    JoinLiveClassroomError.Forbidden);
            }
        }
        else if (!isAdmin && !isTeacher && !isStudent)
        {
            return JoinLiveClassroomResult.Failure(
                JoinLiveClassroomError.Forbidden);
        }

        var displayName = await userProfileRepository.GetDisplayNameAsync(
            userId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = userId.ToString("N");
        }

        var connection = await tokenProvider.GenerateAsync(
            classroom.Id,
            userId,
            displayName.Trim(),
            isModerator,
            cancellationToken);

        return JoinLiveClassroomResult.Success(connection);
    }
}
