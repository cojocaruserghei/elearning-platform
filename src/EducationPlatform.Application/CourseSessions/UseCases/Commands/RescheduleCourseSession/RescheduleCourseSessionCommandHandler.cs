using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;

public sealed class RescheduleCourseSessionCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository courseSessionRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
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

        if (session.Status != CourseSessionStatus.Scheduled)
        {
            return RescheduleCourseSessionResult.Failure(
                RescheduleCourseSessionError.SessionCannotBeRescheduled);
        }

        session.Reschedule(
            request.StartsAt,
            request.EndsAt,
            timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return RescheduleCourseSessionResult.Success();
    }
}
