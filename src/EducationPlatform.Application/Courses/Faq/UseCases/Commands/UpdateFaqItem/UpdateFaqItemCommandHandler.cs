using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Services;
using EducationPlatform.Application.Notifications.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.UpdateFaqItem;

/// <summary>Edits an entry and notifies the Active students; last write wins (spec 012 US4).</summary>
public sealed class UpdateFaqItemCommandHandler(
    CourseContentAccess contentAccess,
    ICourseFaqRepository faq,
    ICourseContentNotifier notifier,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<UpdateFaqItemCommand, UpdateFaqItemResult>
{
    public async Task<UpdateFaqItemResult> Handle(UpdateFaqItemCommand request, CancellationToken cancellationToken)
    {
        var access = await contentAccess.ForChangeAsync(request.CourseId, cancellationToken);
        if (!access.Succeeded)
        {
            return UpdateFaqItemResult.Failure(access.Error switch
            {
                CourseContentAccessError.Forbidden => UpdateFaqItemError.Forbidden,
                CourseContentAccessError.CourseArchived => UpdateFaqItemError.CourseArchived,
                _ => UpdateFaqItemError.NotFound
            });
        }

        var item = await faq.GetByIdAsync(request.CourseId, request.ItemId, cancellationToken);
        if (item is null)
        {
            return UpdateFaqItemResult.Failure(UpdateFaqItemError.NotFound);
        }

        item.Update(request.Question, request.Answer, timeProvider.GetUtcNow());
        await notifier.FaqUpdatedAsync(access.Course!, item, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UpdateFaqItemResult.Success();
    }
}
