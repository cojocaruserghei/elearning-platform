using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;

public sealed class StartCourseSessionCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository courseSessionRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILiveClassroomRepository liveClassroomRepository)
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

        if (session.Status != CourseSessionStatus.Scheduled)
        {
            return StartCourseSessionResult.Failure(
                StartCourseSessionError.SessionCannotBeStarted);
        }

        var now = timeProvider.GetUtcNow();

        session.Start(now);

        var classroom = LiveClassroom.Create(
            session.Id,
            now);

        await liveClassroomRepository.AddAsync(
            classroom,
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return StartCourseSessionResult.Success();
    }
}
