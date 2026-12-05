using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.UpdateCourseSessionDetails;

public sealed class UpdateCourseSessionDetailsCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository courseSessionRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateCourseSessionDetailsCommand, UpdateCourseSessionDetailsResult>
{
    public async Task<UpdateCourseSessionDetailsResult> Handle(
        UpdateCourseSessionDetailsCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return UpdateCourseSessionDetailsResult.Failure(
                UpdateCourseSessionDetailsError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return UpdateCourseSessionDetailsResult.Failure(
                UpdateCourseSessionDetailsError.CourseNotFound);
        }

        var userId = currentUser.UserId.Value;

        var isAdmin = currentUser.IsInRole("Admin");
        var isCourseTeacher =
            currentUser.IsInRole("Teacher") && course.TeacherId == userId;

        if (!isAdmin && !isCourseTeacher)
        {
            return UpdateCourseSessionDetailsResult.Failure(
                UpdateCourseSessionDetailsError.Forbidden);
        }

        var session = await courseSessionRepository.GetByIdAsync(
            request.SessionId,
            cancellationToken);

        if (session is null)
        {
            return UpdateCourseSessionDetailsResult.Failure(
                UpdateCourseSessionDetailsError.SessionNotFound);
        }

        if (session.CourseId != request.CourseId)
        {
            return UpdateCourseSessionDetailsResult.Failure(
                UpdateCourseSessionDetailsError.SessionDoesNotBelongToCourse);
        }

        if (course.Status == CourseStatus.Archived)
        {
            return UpdateCourseSessionDetailsResult.Failure(
                UpdateCourseSessionDetailsError.CourseArchived);
        }

        if (session.Status != CourseSessionStatus.Scheduled)
        {
            return UpdateCourseSessionDetailsResult.Failure(
                UpdateCourseSessionDetailsError.SessionCannotBeUpdated);
        }

        session.UpdateDetails(
            request.Title,
            request.Description,
            timeProvider.GetUtcNow());

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // The session or its course changed after it was read (for example, the course was
            // archived and its sessions cancelled); nothing was saved.
            return UpdateCourseSessionDetailsResult.Failure(
                UpdateCourseSessionDetailsError.ConcurrentChange);
        }

        return UpdateCourseSessionDetailsResult.Success();
    }
}
