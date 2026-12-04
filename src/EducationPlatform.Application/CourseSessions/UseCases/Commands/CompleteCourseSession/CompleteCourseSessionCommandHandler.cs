using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Jobs.DeleteClassroomRoom;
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
    IClassroomHandRaiseStore classroomHandRaiseStore,
    IJobScheduler jobScheduler)
    : IRequestHandler<CompleteCourseSessionCommand, CompleteCourseSessionResult>
{
    // Spec 004 FR-014: the LiveKit room is deleted this long after the classroom closes.
    public static readonly TimeSpan RoomDeletionDelay = TimeSpan.FromMinutes(5);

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

        if (classroom is not null)
        {
            classroom.Close(now);

            // Handed to the job storage only after the save below succeeds.
            jobScheduler.Schedule(
                new DeleteClassroomRoomJob(classroom.Id),
                now.Add(RoomDeletionDelay));
        }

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
