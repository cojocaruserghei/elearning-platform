using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Domain.Entities;
using MediatR;

namespace EducationPlatform.Application.Courses.Covers.UseCases.Commands.RemoveCourseCover;

/// <summary>
/// Clears the cover and any pending upload; their folders are deleted in the background (019 research R9).
/// Succeeds when there is no cover too. A save that meets a concurrent write re-reads the course and tries
/// once more (research R7).
/// </summary>
public sealed class RemoveCourseCoverCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courses,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<RemoveCourseCoverCommand, RemoveCourseCoverResult>
{
    private const int Attempts = 2;

    public async Task<RemoveCourseCoverResult> Handle(RemoveCourseCoverCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return RemoveCourseCoverResult.Failure(RemoveCourseCoverError.Forbidden);
        }

        for (var attempt = 1; ; attempt++)
        {
            var course = await courses.GetByIdAsync(request.CourseId, cancellationToken);
            if (course is null)
            {
                return RemoveCourseCoverResult.Failure(RemoveCourseCoverError.NotFound);
            }

            if (!CanManage(course))
            {
                return RemoveCourseCoverResult.Failure(RemoveCourseCoverError.Forbidden);
            }

            if (course.CoverId is null && course.PendingCoverUploadId is null && course.CoverUploadStatus is null)
            {
                return RemoveCourseCoverResult.Success();
            }

            var (coverId, pendingUploadId) = course.RemoveCover(timeProvider.GetUtcNow());
            foreach (var id in new[] { coverId, pendingUploadId })
            {
                if (id is { } folder)
                {
                    jobScheduler.Enqueue(new DeleteStoredFolderJob(StorageKeys.CourseCoverPrefix(course.Id, folder)));
                }
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return RemoveCourseCoverResult.Success();
            }
            catch (ConcurrencyConflictException) when (attempt < Attempts)
            {
                unitOfWork.DiscardChanges();
            }
        }
    }

    private bool CanManage(Course course) =>
        currentUser.IsInRole("Admin") ||
        (currentUser.IsInRole("Teacher") && course.TeacherId == currentUser.UserId);
}
