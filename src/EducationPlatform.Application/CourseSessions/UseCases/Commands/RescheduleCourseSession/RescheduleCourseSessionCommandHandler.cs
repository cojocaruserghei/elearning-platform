using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;

public sealed class RescheduleCourseSessionCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository courseSessionRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ISessionChangeNotifier sessionChangeNotifier)
    : IRequestHandler<RescheduleCourseSessionCommand, RescheduleCourseSessionResult>
{
    public async Task<RescheduleCourseSessionResult> Handle(
        RescheduleCourseSessionCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return RescheduleCourseSessionResult.Failure(
                RescheduleCourseSessionError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return RescheduleCourseSessionResult.Failure(
                RescheduleCourseSessionError.CourseNotFound);
        }

        var userId = currentUser.UserId.Value;

        var isAdmin = currentUser.IsInRole("Admin");
        var isCourseTeacher =
            currentUser.IsInRole("Teacher") && course.TeacherId == userId;

        if (!isAdmin && !isCourseTeacher)
        {
            return RescheduleCourseSessionResult.Failure(
                RescheduleCourseSessionError.Forbidden);
        }

        var session = await courseSessionRepository.GetByIdAsync(
            request.SessionId,
            cancellationToken);

        if (session is null)
        {
            return RescheduleCourseSessionResult.Failure(
                RescheduleCourseSessionError.SessionNotFound);
        }

        if (session.CourseId != request.CourseId)
        {
            return RescheduleCourseSessionResult.Failure(
                RescheduleCourseSessionError.SessionDoesNotBelongToCourse);
        }

        if (course.Status == CourseStatus.Archived)
        {
            return RescheduleCourseSessionResult.Failure(
                RescheduleCourseSessionError.CourseArchived);
        }

        if (session.Status != CourseSessionStatus.Scheduled)
        {
            return RescheduleCourseSessionResult.Failure(
                RescheduleCourseSessionError.SessionCannotBeRescheduled);
        }

        // 003 FR-003b: the session's own current times don't count.
        if (await courseSessionRepository.HasOverlappingSessionAsync(
                course.TeacherId,
                request.StartsAt,
                request.EndsAt,
                session.Id,
                cancellationToken))
        {
            return RescheduleCourseSessionResult.Failure(
                RescheduleCourseSessionError.ScheduleOverlap);
        }

        var previousStartsAt = session.StartsAt;
        var previousEndsAt = session.EndsAt;

        session.Reschedule(
            request.StartsAt,
            request.EndsAt,
            timeProvider.GetUtcNow(),
            request.Reason);

        // 003 FR-015: saved with the change or not at all.
        await sessionChangeNotifier.SessionRescheduledAsync(
            course,
            session,
            previousStartsAt,
            previousEndsAt,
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
            return RescheduleCourseSessionResult.Failure(
                RescheduleCourseSessionError.ConcurrentChange);
        }

        return RescheduleCourseSessionResult.Success();
    }
}
