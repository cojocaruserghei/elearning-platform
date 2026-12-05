using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CreateCourseSession;

public sealed class CreateCourseSessionCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository courseSessionRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ISessionChangeNotifier sessionChangeNotifier)
    : IRequestHandler<CreateCourseSessionCommand, CreateCourseSessionResult>
{
    public async Task<CreateCourseSessionResult> Handle(
        CreateCourseSessionCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return CreateCourseSessionResult.Failure(
                CreateCourseSessionError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return CreateCourseSessionResult.Failure(
                CreateCourseSessionError.CourseNotFound);
        }

        var isAdmin = currentUser.IsInRole("Admin");

        var isOwnerTeacher =
            currentUser.IsInRole("Teacher") &&
            course.TeacherId == currentUser.UserId.Value;

        if (!isAdmin && !isOwnerTeacher)
        {
            return CreateCourseSessionResult.Failure(
                CreateCourseSessionError.Forbidden);
        }

        if (course.Status == CourseStatus.Archived)
        {
            return CreateCourseSessionResult.Failure(
                CreateCourseSessionError.CourseArchived);
        }

        // 003 FR-003b: across all the courses of the course's teacher, also when an admin schedules.
        if (await courseSessionRepository.HasOverlappingSessionAsync(
                course.TeacherId,
                request.StartsAt,
                request.EndsAt,
                excludedSessionId: null,
                cancellationToken))
        {
            return CreateCourseSessionResult.Failure(
                CreateCourseSessionError.ScheduleOverlap);
        }

        var now = timeProvider.GetUtcNow();

        var session = CourseSession.Create(
            course.Id,
            request.Title,
            request.Description,
            request.StartsAt,
            request.EndsAt,
            now);

        await courseSessionRepository.AddAsync(
            session,
            cancellationToken);

        // 003 FR-015: saved with the session or not at all.
        await sessionChangeNotifier.SessionScheduledAsync(course, session, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CreateCourseSessionResult.Success(session);
    }
}
