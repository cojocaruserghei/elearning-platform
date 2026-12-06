using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Recordings.Jobs.StartSessionRecording;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;
using INotificationPublisher = EducationPlatform.Application.Notifications.Interfaces.INotificationPublisher;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;

public sealed class StartCourseSessionCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository courseSessionRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILiveClassroomRepository liveClassroomRepository,
    ICourseInvitationRepository invitationRepository,
    IJobScheduler jobScheduler,
    IEnrollmentRepository enrollmentRepository,
    INotificationPublisher notificationPublisher)
    : IRequestHandler<StartCourseSessionCommand, StartCourseSessionResult>
{
    public async Task<StartCourseSessionResult> Handle(
        StartCourseSessionCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return StartCourseSessionResult.Failure(
                StartCourseSessionError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return StartCourseSessionResult.Failure(
                StartCourseSessionError.CourseNotFound);
        }

        var userId = currentUser.UserId.Value;

        var isAdmin = currentUser.IsInRole("Admin");
        var isCourseTeacher =
            currentUser.IsInRole("Teacher") && course.TeacherId == userId;

        if (!isAdmin && !isCourseTeacher)
        {
            return StartCourseSessionResult.Failure(
                StartCourseSessionError.Forbidden);
        }

        var session = await courseSessionRepository.GetByIdAsync(
            request.SessionId,
            cancellationToken);

        if (session is null)
        {
            return StartCourseSessionResult.Failure(
                StartCourseSessionError.SessionNotFound);
        }

        if (session.CourseId != request.CourseId)
        {
            return StartCourseSessionResult.Failure(
                StartCourseSessionError.SessionDoesNotBelongToCourse);
        }

        if (course.Status == CourseStatus.Archived)
        {
            return StartCourseSessionResult.Failure(
                StartCourseSessionError.CourseArchived);
        }

        if (session.Status != CourseSessionStatus.Scheduled)
        {
            return StartCourseSessionResult.Failure(
                StartCourseSessionError.SessionCannotBeStarted);
        }

        var now = timeProvider.GetUtcNow();

        // 003 FR-005a.
        if (!session.IsInStartWindow(now))
        {
            return StartCourseSessionResult.Failure(
                StartCourseSessionError.OutsideStartWindow);
        }

        session.Start(now);

        var classroom = LiveClassroom.Create(
            session.Id,
            now);

        await liveClassroomRepository.AddAsync(
            classroom,
            cancellationToken);

        // 008 research R5 and 003 FR-017: the first start ends every Pending invitation, in the same save.
        foreach (var invitation in await invitationRepository.GetPendingByCourseForUpdateAsync(
                     course.Id,
                     cancellationToken))
        {
            invitation.Expire(now);
        }

        // 017 FR-016a: "is live" to the Active students, in-app only, in the same save.
        var students = await enrollmentRepository.GetActiveStudentIdsAsync(course.Id, cancellationToken);

        if (students.Count > 0)
        {
            var payload = new SessionStartedPayload(
                course.Id,
                course.Title,
                session.Id,
                session.Title,
                classroom.Id);

            await notificationPublisher.PublishAsync(
                new NotificationRequest(
                    NotificationType.SessionStarted,
                    students,
                    payload,
                    DedupKey: recipient => SessionStartedPayload.DedupKey(session.Id, recipient.UserId)),
                cancellationToken);
        }

        // 013 FR-001: handed to the job storage only after the save below succeeds.
        jobScheduler.Enqueue(new StartSessionRecordingJob(session.Id));

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // The session or its course changed after it was read (for example, the course was
            // archived and its sessions cancelled); nothing was saved.
            return StartCourseSessionResult.Failure(
                StartCourseSessionError.ConcurrentChange);
        }

        return StartCourseSessionResult.Success();
    }
}
