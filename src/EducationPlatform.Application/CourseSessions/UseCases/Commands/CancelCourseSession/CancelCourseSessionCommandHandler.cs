using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;

public sealed class CancelCourseSessionCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository courseSessionRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ISessionChangeNotifier sessionChangeNotifier)
    : IRequestHandler<CancelCourseSessionCommand, CancelCourseSessionResult>
{
    public async Task<CancelCourseSessionResult> Handle(
        CancelCourseSessionCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return CancelCourseSessionResult.Failure(
                CancelCourseSessionError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return CancelCourseSessionResult.Failure(
                CancelCourseSessionError.CourseNotFound);
        }

        var userId = currentUser.UserId.Value;

        var isAdmin = currentUser.IsInRole("Admin");
        var isCourseTeacher =
            currentUser.IsInRole("Teacher") && course.TeacherId == userId;

        if (!isAdmin && !isCourseTeacher)
        {
            return CancelCourseSessionResult.Failure(
                CancelCourseSessionError.Forbidden);
        }

        var session = await courseSessionRepository.GetByIdAsync(
            request.SessionId,
            cancellationToken);

        if (session is null)
        {
            return CancelCourseSessionResult.Failure(
                CancelCourseSessionError.SessionNotFound);
        }

        if (session.CourseId != request.CourseId)
        {
            return CancelCourseSessionResult.Failure(
                CancelCourseSessionError.SessionDoesNotBelongToCourse);
        }

        if (course.Status == CourseStatus.Archived)
        {
            return CancelCourseSessionResult.Failure(
                CancelCourseSessionError.CourseArchived);
        }

        if (session.Status != CourseSessionStatus.Scheduled)
        {
            return CancelCourseSessionResult.Failure(
                CancelCourseSessionError.SessionCannotBeCancelled);
        }

        session.Cancel(timeProvider.GetUtcNow(), request.Reason);

        // 003 FR-015: saved with the change or not at all.
        await sessionChangeNotifier.SessionCancelledAsync(
            course,
            session,
            session.LastChangeReason,
            cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // The session or its course changed after it was read (for example, the course was
            // archived and its sessions cancelled); nothing was saved.
            return CancelCourseSessionResult.Failure(
                CancelCourseSessionError.ConcurrentChange);
        }

        return CancelCourseSessionResult.Success();
    }
}
