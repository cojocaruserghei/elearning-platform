using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Jobs.DeleteClassroomRoom;
using EducationPlatform.Application.Recordings.Jobs.StopSessionRecording;
using EducationPlatform.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CompleteCourseSession;

public sealed class CompleteCourseSessionCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository courseSessionRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILiveClassroomRepository liveClassroomRepository,
    IClassroomHandRaiseStore classroomHandRaiseStore,
    IJobScheduler jobScheduler,
    IClassroomNotifier classroomNotifier,
    ILogger<CompleteCourseSessionCommandHandler> logger)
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

        if (course.Status == CourseStatus.Archived)
        {
            return CompleteCourseSessionResult.Failure(
                CompleteCourseSessionError.CourseArchived);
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

        // 013 research R2: stops the recording after the save; a session that never recorded is a no-op.
        jobScheduler.Enqueue(new StopSessionRecordingJob(session.Id));

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // The session or its course changed after it was read (for example, the course was
            // archived and its sessions cancelled); nothing was saved.
            return CompleteCourseSessionResult.Failure(
                CompleteCourseSessionError.ConcurrentChange);
        }

        if (classroom is not null)
        {
            // The session is already Completed. These two side effects are best effort: a Redis or
            // SignalR failure is logged and must not turn a saved completion into an error.
            await ClearRaisedHandsAsync(classroom.Id, cancellationToken);
            await NotifyClassroomClosedAsync(classroom.Id, cancellationToken);
        }

        return CompleteCourseSessionResult.Success();
    }

    private async Task ClearRaisedHandsAsync(Guid classroomId, CancellationToken cancellationToken)
    {
        try
        {
            await classroomHandRaiseStore.ClearAsync(classroomId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(
                exception,
                "Could not clear the raised hands of closed classroom {ClassroomId}.",
                classroomId);
        }
    }

    private async Task NotifyClassroomClosedAsync(Guid classroomId, CancellationToken cancellationToken)
    {
        try
        {
            await classroomNotifier.ClassroomClosedAsync(classroomId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(
                exception,
                "Could not tell the clients of classroom {ClassroomId} that it closed.",
                classroomId);
        }
    }
}
