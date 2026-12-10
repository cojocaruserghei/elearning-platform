using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;

/// <summary>
/// Admin-only: moves a Draft or Published course to another active Teacher (001 FR-006b). The previous
/// teacher loses access; sessions and enrollments stay with the course. 027: refused while a session is Live,
/// and on success the change is recorded and both teachers are notified, all in one save.
/// </summary>
public sealed class ReassignCourseTeacherCommandHandler(
    IUnitOfWork unitOfWork,
    ICourseRepository courseRepository,
    ICourseSessionRepository sessionRepository,
    ICourseTeacherChangeRepository teacherChangeRepository,
    ITeacherValidator teacherValidator,
    IUserProfileRepository userProfiles,
    ICourseTeacherNotifier notifier,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<ReassignCourseTeacherCommand, ReassignCourseTeacherResult>
{
    private const int Attempts = 2;

    /// <summary>
    /// Runs the change, and once more after re-reading the course when a concurrent write (for example a
    /// finishing cover job) changed it first (019 research R7). Discarding drops the history entry and the
    /// notifications of the first attempt, so each is added once.
    /// </summary>
    public async Task<ReassignCourseTeacherResult> Handle(
        ReassignCourseTeacherCommand request,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await HandleOnceAsync(request, cancellationToken);
            }
            catch (ConcurrencyConflictException) when (attempt < Attempts)
            {
                unitOfWork.DiscardChanges();
            }
        }
    }

    private async Task<ReassignCourseTeacherResult> HandleOnceAsync(
        ReassignCourseTeacherCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is not { } adminId ||
            !currentUser.IsInRole("Admin"))
        {
            return ReassignCourseTeacherResult.Failure(
                ReassignCourseTeacherError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (course is null)
        {
            return ReassignCourseTeacherResult.Failure(
                ReassignCourseTeacherError.NotFound);
        }

        if (course.Status == CourseStatus.Archived)
        {
            return ReassignCourseTeacherResult.Failure(
                ReassignCourseTeacherError.Archived);
        }

        // 027 research R3: a session started in the same instant can still pass; access follows TeacherId.
        var sessions = await sessionRepository.GetByCourseAsync(course.Id, cancellationToken);

        if (sessions.Any(session => session.Status == CourseSessionStatus.Live))
        {
            return ReassignCourseTeacherResult.Failure(
                ReassignCourseTeacherError.SessionLive);
        }

        if (request.TeacherId == course.TeacherId)
        {
            return ReassignCourseTeacherResult.Failure(
                ReassignCourseTeacherError.SameTeacher);
        }

        if (!await teacherValidator.IsActiveTeacherAsync(
                request.TeacherId,
                cancellationToken))
        {
            return ReassignCourseTeacherResult.Failure(
                ReassignCourseTeacherError.InvalidTeacher);
        }

        var previousTeacherId = course.TeacherId;
        var now = timeProvider.GetUtcNow();

        course.ReassignTeacher(request.TeacherId, now);

        await teacherChangeRepository.AddAsync(
            CourseTeacherChange.Create(course.Id, adminId, previousTeacherId, request.TeacherId, now),
            cancellationToken);

        await notifier.TeacherChangedAsync(course, previousTeacherId, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var teacher = await userProfiles.GetSummaryAsync(request.TeacherId, cancellationToken);

        return ReassignCourseTeacherResult.Success(
            course,
            string.IsNullOrWhiteSpace(teacher?.DisplayName) ? null : teacher.DisplayName);
    }
}
