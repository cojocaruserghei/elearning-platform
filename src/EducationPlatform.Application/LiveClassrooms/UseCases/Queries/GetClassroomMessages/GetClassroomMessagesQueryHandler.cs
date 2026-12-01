using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomMessages;

public sealed class GetClassroomMessagesQueryHandler(
    ICurrentUser currentUser,
    ILiveClassroomRepository classroomRepository,
    ICourseSessionRepository courseSessionRepository,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository,
    IClassroomMessageRepository messageRepository)
    : IRequestHandler<GetClassroomMessagesQuery, GetClassroomMessagesResult>
{
    public async Task<GetClassroomMessagesResult> Handle(
        GetClassroomMessagesQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is not Guid userId)
        {
            return GetClassroomMessagesResult.Failure(
                GetClassroomMessagesError.Forbidden);
        }

        if (request.Limit is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.Limit),
                "Message history limit must be between 1 and 100.");
        }

        var classroom = await classroomRepository.GetByIdAsync(
            request.ClassroomId,
            cancellationToken);

        if (classroom is null)
        {
            return GetClassroomMessagesResult.Failure(
                GetClassroomMessagesError.NotFound);
        }

        if (classroom.Status != LiveClassroomStatus.Open)
        {
            return GetClassroomMessagesResult.Failure(
                GetClassroomMessagesError.ClassroomClosed);
        }

        var session = await courseSessionRepository.GetByIdAsync(
            classroom.CourseSessionId,
            cancellationToken);

        if (session is null)
        {
            return GetClassroomMessagesResult.Failure(
                GetClassroomMessagesError.NotFound);
        }

        var course = await courseRepository.GetByIdAsync(
            session.CourseId,
            cancellationToken);

        if (course is null)
        {
            return GetClassroomMessagesResult.Failure(
                GetClassroomMessagesError.NotFound);
        }

        var isAdmin = currentUser.IsInRole("Admin");
        var isTeacher = currentUser.IsInRole("Teacher");
        var isStudent = currentUser.IsInRole("Student");

        if (!isAdmin && isTeacher && course.TeacherId != userId)
        {
            return GetClassroomMessagesResult.Failure(
                GetClassroomMessagesError.Forbidden);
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
                return GetClassroomMessagesResult.Failure(
                    GetClassroomMessagesError.Forbidden);
            }
        }
        else if (!isAdmin && !isTeacher && !isStudent)
        {
            return GetClassroomMessagesResult.Failure(
                GetClassroomMessagesError.Forbidden);
        }

        var messages = await messageRepository.GetRecentAsync(
            classroom.Id,
            request.Limit,
            cancellationToken);

        var response = messages
            .Select(message => new ClassroomChatMessage(
                message.Id,
                message.SenderId,
                message.SenderDisplayName,
                message.Content,
                message.SentAt))
            .ToList();

        return GetClassroomMessagesResult.Success(response);
    }
}
