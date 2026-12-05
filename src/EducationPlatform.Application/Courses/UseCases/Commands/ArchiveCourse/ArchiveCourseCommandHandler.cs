using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;

public sealed class ArchiveCourseCommandHandler(
    IUnitOfWork unitOfWork,
    ICourseRepository courseRepository,
    ICourseSessionRepository sessionRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ICourseInvitationRepository invitationRepository)
    : IRequestHandler<ArchiveCourseCommand, ArchiveCourseResult>
{
    public async Task<ArchiveCourseResult> Handle(
        ArchiveCourseCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ArchiveCourseResult.Failure(
                ArchiveCourseError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (course is null)
        {
            return ArchiveCourseResult.Failure(
                ArchiveCourseError.NotFound);
        }

        var isAdmin = currentUser.IsInRole("Admin");

        var isOwnerTeacher =
            currentUser.IsInRole("Teacher") &&
            course.TeacherId == currentUser.UserId.Value;

        if (!isAdmin && !isOwnerTeacher)
        {
            return ArchiveCourseResult.Failure(
                ArchiveCourseError.Forbidden);
        }

        if (course.Status == CourseStatus.Archived)
        {
            return ArchiveCourseResult.Failure(
                ArchiveCourseError.InvalidStatus);
        }

        // Tracked, so the cancellations below are saved with the course (FR-006a).
        var sessions = await sessionRepository.GetByCourseForUpdateAsync(
            course.Id,
            cancellationToken);

        if (sessions.Any(session => session.Status == CourseSessionStatus.Live))
        {
            return ArchiveCourseResult.Failure(
                ArchiveCourseError.SessionLive);
        }

        var now = timeProvider.GetUtcNow();

        foreach (var session in sessions.Where(
                     session => session.Status == CourseSessionStatus.Scheduled))
        {
            session.Cancel(now);
        }

        course.Archive(now);

        // 008 research R5: Pending invitations are revoked in the same save.
        foreach (var invitation in await invitationRepository.GetPendingByCourseForUpdateAsync(
                     course.Id,
                     cancellationToken))
        {
            invitation.Revoke(now);
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // A session was started or changed after it was read; nothing was saved.
            return ArchiveCourseResult.Failure(
                ArchiveCourseError.ConcurrentChange);
        }

        return ArchiveCourseResult.Success(course);
    }
}
