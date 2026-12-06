using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Courses.Services;
using MediatR;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Commands.DeleteCourseMaterial;

/// <summary>
/// Removes a material of any scan status and deletes its object in the background, in the same unit of
/// work (spec 012 US3, research R10). The quota frees up with the row. Notifies no one.
/// </summary>
public sealed class DeleteCourseMaterialCommandHandler(
    CourseContentAccess contentAccess,
    ICourseMaterialRepository materials,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteCourseMaterialCommand, DeleteCourseMaterialResult>
{
    public async Task<DeleteCourseMaterialResult> Handle(DeleteCourseMaterialCommand request, CancellationToken cancellationToken)
    {
        var access = await contentAccess.ForChangeAsync(request.CourseId, cancellationToken);
        if (!access.Succeeded)
        {
            return DeleteCourseMaterialResult.Failure(access.Error switch
            {
                CourseContentAccessError.Forbidden => DeleteCourseMaterialError.Forbidden,
                CourseContentAccessError.CourseArchived => DeleteCourseMaterialError.CourseArchived,
                _ => DeleteCourseMaterialError.NotFound
            });
        }

        var material = await materials.GetByIdAsync(request.CourseId, request.MaterialId, cancellationToken);
        if (material is null)
        {
            return DeleteCourseMaterialResult.Failure(DeleteCourseMaterialError.NotFound);
        }

        materials.Remove(material);
        jobScheduler.Enqueue(new DeleteStoredFileJob(material.StorageKey));

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Deleted by another request first.
            return DeleteCourseMaterialResult.Failure(DeleteCourseMaterialError.NotFound);
        }

        return DeleteCourseMaterialResult.Success();
    }
}
