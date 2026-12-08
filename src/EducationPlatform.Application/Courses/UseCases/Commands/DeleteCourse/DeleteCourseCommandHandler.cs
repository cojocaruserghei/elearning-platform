using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.DeleteCourse;

/// <summary>
/// Hard-deletes a Draft course with no sessions and no enrollments (FR-014a). Anything else must
/// be archived instead.
/// </summary>
public sealed class DeleteCourseCommandHandler(
    IUnitOfWork unitOfWork,
    ICourseRepository courseRepository,
    ICurrentUser currentUser,
    IJobScheduler jobScheduler)
    : IRequestHandler<DeleteCourseCommand, DeleteCourseResult>
{
    private const int Attempts = 2;

    /// <summary>
    /// Runs the change, and once more after re-reading the course when a concurrent write (for example a
    /// finishing cover job) changed it first (019 research R7).
    /// </summary>
    public async Task<DeleteCourseResult> Handle(
        DeleteCourseCommand request,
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

    private async Task<DeleteCourseResult> HandleOnceAsync(
        DeleteCourseCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return DeleteCourseResult.Failure(
                DeleteCourseError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (course is null)
        {
            return DeleteCourseResult.Failure(
                DeleteCourseError.NotFound);
        }

        var isAdmin = currentUser.IsInRole("Admin");

        var isOwnerTeacher =
            currentUser.IsInRole("Teacher") &&
            course.TeacherId == currentUser.UserId.Value;

        if (!isAdmin && !isOwnerTeacher)
        {
            return DeleteCourseResult.Failure(
                DeleteCourseError.Forbidden);
        }

        if (course.Status != CourseStatus.Draft)
        {
            return DeleteCourseResult.Failure(
                DeleteCourseError.InvalidStatus);
        }

        if (await courseRepository.HasContentAsync(course.Id, cancellationToken))
        {
            return DeleteCourseResult.Failure(
                DeleteCourseError.HasContent);
        }

        course.EnsureCanBeDeleted();
        courseRepository.Remove(course);

        // 019 FR-007: the cover files go too. The scheduler hands the job over when the save commits.
        jobScheduler.Enqueue(new DeleteStoredFolderJob(StorageKeys.CourseCoversPrefix(course.Id)));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DeleteCourseResult.Success();
    }
}
