using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SendClassroomMessage;

public sealed class SendClassroomMessageCommandHandler(
    ICurrentUser currentUser,
    ILiveClassroomRepository classroomRepository,
    ICourseSessionRepository courseSessionRepository,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository,
    IUserProfileRepository userProfileRepository,
    IClassroomMessageRepository messageRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<SendClassroomMessageCommand, SendClassroomMessageResult>
{
    public async Task<SendClassroomMessageResult> Handle(
        SendClassroomMessageCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is not Guid userId)
        {
            return SendClassroomMessageResult.Failure(
                SendClassroomMessageError.Forbidden);
        }

        var classroom = await classroomRepository.GetByIdAsync(
            request.ClassroomId,
            cancellationToken);

        if (classroom is null)
        {
            return SendClassroomMessageResult.Failure(
                SendClassroomMessageError.NotFound);
        }

        if (classroom.Status != LiveClassroomStatus.Open)
        {
            return SendClassroomMessageResult.Failure(
                SendClassroomMessageError.ClassroomClosed);
        }

        var session = await courseSessionRepository.GetByIdAsync(
            classroom.CourseSessionId,
            cancellationToken);

        if (session is null)
        {
            return SendClassroomMessageResult.Failure(
                SendClassroomMessageError.NotFound);
        }

        var course = await courseRepository.GetByIdAsync(
            session.CourseId,
            cancellationToken);

        if (course is null)
        {
            return SendClassroomMessageResult.Failure(
                SendClassroomMessageError.NotFound);
        }

        var isAdmin = currentUser.IsInRole("Admin");
        var isTeacher = currentUser.IsInRole("Teacher");
        var isStudent = currentUser.IsInRole("Student");

        if (!isAdmin && isTeacher && course.TeacherId != userId)
        {
            return SendClassroomMessageResult.Failure(
                SendClassroomMessageError.Forbidden);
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
                return SendClassroomMessageResult.Failure(
                    SendClassroomMessageError.Forbidden);
            }
        }
        else if (!isAdmin && !isTeacher && !isStudent)
        {
            return SendClassroomMessageResult.Failure(
                SendClassroomMessageError.Forbidden);
        }

        var displayName = await userProfileRepository.GetDisplayNameAsync(
            userId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = userId.ToString("N");
        }

        var now = timeProvider.GetUtcNow();

        var message = ClassroomMessage.Create(
            classroom.Id,
            userId,
            displayName,
            request.Content,
            now);

        await messageRepository.AddAsync(
            message,
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new ClassroomChatMessage(
            message.Id,
            message.SenderId,
            message.SenderDisplayName,
            message.Content,
            message.SentAt);

        return SendClassroomMessageResult.Success(response);
    }
}
