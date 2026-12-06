using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Services;
using MediatR;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.DeleteFaqItem;

/// <summary>
/// Removes an entry; the others keep their relative order, gaps allowed (contracts/faq-api.md). Notifies
/// no one (US4 AC2).
/// </summary>
public sealed class DeleteFaqItemCommandHandler(
    CourseContentAccess contentAccess,
    ICourseFaqRepository faq,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteFaqItemCommand, DeleteFaqItemResult>
{
    public async Task<DeleteFaqItemResult> Handle(DeleteFaqItemCommand request, CancellationToken cancellationToken)
    {
        var access = await contentAccess.ForChangeAsync(request.CourseId, cancellationToken);
        if (!access.Succeeded)
        {
            return DeleteFaqItemResult.Failure(access.Error switch
            {
                CourseContentAccessError.Forbidden => DeleteFaqItemError.Forbidden,
                CourseContentAccessError.CourseArchived => DeleteFaqItemError.CourseArchived,
                _ => DeleteFaqItemError.NotFound
            });
        }

        var item = await faq.GetByIdAsync(request.CourseId, request.ItemId, cancellationToken);
        if (item is null)
        {
            return DeleteFaqItemResult.Failure(DeleteFaqItemError.NotFound);
        }

        faq.Remove(item);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Deleted by another request first.
            return DeleteFaqItemResult.Failure(DeleteFaqItemError.NotFound);
        }

        return DeleteFaqItemResult.Success();
    }
}
