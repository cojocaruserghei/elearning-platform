using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.PublishCourse;

public sealed class PublishCourseCommandHandler(
    IUnitOfWork unitOfWork,
    ICourseRepository courseRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<PublishCourseCommand, PublishCourseResult>
{
    private const int Attempts = 2;

    /// <summary>
    /// Runs the change, and once more after re-reading the course when a concurrent write (for example a
    /// finishing cover job) changed it first (019 research R7).
    /// </summary>
    public async Task<PublishCourseResult> Handle(
        PublishCourseCommand request,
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

    private async Task<PublishCourseResult> HandleOnceAsync(
        PublishCourseCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return PublishCourseResult.Failure(
                PublishCourseError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (course is null)
        {
            return PublishCourseResult.Failure(
                PublishCourseError.NotFound);
        }

        var isAdmin = currentUser.IsInRole("Admin");

        var isOwnerTeacher =
            currentUser.IsInRole("Teacher") &&
            course.TeacherId == currentUser.UserId.Value;

        if (!isAdmin && !isOwnerTeacher)
        {
            return PublishCourseResult.Failure(
                PublishCourseError.Forbidden);
        }

        if (course.Status != CourseStatus.Draft)
        {
            return PublishCourseResult.Failure(
                PublishCourseError.InvalidStatus);
        }

        course.Publish(timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return PublishCourseResult.Success(course);
    }
}
