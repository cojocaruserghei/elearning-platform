using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Services;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using MediatR;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.AddFaqItem;

/// <summary>
/// Adds an entry at the end (<c>max + 1</c>) and notifies the Active students (spec 012 US4, research R11).
/// </summary>
public sealed class AddFaqItemCommandHandler(
    CourseContentAccess contentAccess,
    ICourseFaqRepository faq,
    ICourseContentNotifier notifier,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<AddFaqItemCommand, AddFaqItemResult>
{
    public async Task<AddFaqItemResult> Handle(AddFaqItemCommand request, CancellationToken cancellationToken)
    {
        var access = await contentAccess.ForChangeAsync(request.CourseId, cancellationToken);
        if (!access.Succeeded)
        {
            return AddFaqItemResult.Failure(access.Error switch
            {
                CourseContentAccessError.Forbidden => AddFaqItemError.Forbidden,
                CourseContentAccessError.CourseArchived => AddFaqItemError.CourseArchived,
                _ => AddFaqItemError.NotFound
            });
        }

        if (await faq.CountAsync(request.CourseId, cancellationToken) >= FaqLimits.MaxItemsPerCourse)
        {
            return AddFaqItemResult.Failure(AddFaqItemError.FaqLimitReached);
        }

        var sortOrder = await faq.GetMaxSortOrderAsync(request.CourseId, cancellationToken) + 1;
        var item = CourseFaqItem.Create(
            Guid.CreateVersion7(),
            request.CourseId,
            request.Question,
            request.Answer,
            sortOrder,
            timeProvider.GetUtcNow());

        await faq.AddAsync(item, cancellationToken);
        await notifier.FaqUpdatedAsync(access.Course!, item, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return AddFaqItemResult.Success(item);
    }
}
