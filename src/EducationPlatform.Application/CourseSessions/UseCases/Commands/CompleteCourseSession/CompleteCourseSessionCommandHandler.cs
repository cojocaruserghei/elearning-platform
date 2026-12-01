using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CompleteCourseSession;

public sealed class CompleteCourseSessionCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository courseSessionRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILiveClassroomRepository liveClassroomRepository,
    IClassroomHandRaiseStore classroomHandRaiseStore)
    : IRequestHandler<CompleteCourseSessionCommand, CompleteCourseSessionResult>
{
    public async Task<CompleteCourseSessionResult> Handle(
        CompleteCourseSessionCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return CompleteCourseSessionResult.Failure(
                CompleteCourseSessionError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return CompleteCourseSessionResult.Failure(
                CompleteCourseSessionError.CourseNotFound);
        }

        var userId = currentUser.UserId.Value;

        var isAdmin = currentUser.IsInRole("Admin");
        var isCourseTeacher =
            currentUser.IsInRole("Teacher") && course.TeacherId == userId;

        if (!isAdmin && !isCourseTeacher)
        {
            return CompleteCourseSessionResult.Failure(
                CompleteCourseSessionError.Forbidden);
        }

        var session = await courseSessionRepository.GetByIdAsync(
            request.SessionId,
            cancellationToken);

        if (session is null)
        {
            return CompleteCourseSessionResult.Failure(
                CompleteCourseSessionError.SessionNotFound);
        }

        if (session.CourseId != request.CourseId)
        {
            return CompleteCourseSessionResult.Failure(
                CompleteCourseSessionError.SessionDoesNotBelongToCourse);
        }

        if (session.Status != CourseSessionStatus.Live)
        {
            return CompleteCourseSessionResult.Failure(
                CompleteCourseSessionError.SessionCannotBeCompleted);
        }

        var now = timeProvider.GetUtcNow();

        session.Complete(now);

        var classroom = await liveClassroomRepository
            .GetByCourseSessionIdAsync(session.Id, cancellationToken);

        classroom?.Close(now);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (classroom is not null)
        {
            await classroomHandRaiseStore.ClearAsync(
                classroom.Id,
                cancellationToken);
        }

        return CompleteCourseSessionResult.Success();
    }
}
