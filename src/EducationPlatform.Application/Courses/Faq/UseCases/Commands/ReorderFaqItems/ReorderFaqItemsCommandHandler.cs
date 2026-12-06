using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Services;
using MediatR;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.ReorderFaqItems;

/// <summary>
/// Rewrites <c>SortOrder</c> as 0, 1, 2… in one save when the IDs are exactly the course's entries
/// (research R11). Notifies no one (US4 AC2).
/// </summary>
public sealed class ReorderFaqItemsCommandHandler(
    CourseContentAccess contentAccess,
    ICourseFaqRepository faq,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<ReorderFaqItemsCommand, ReorderFaqItemsResult>
{
    public async Task<ReorderFaqItemsResult> Handle(ReorderFaqItemsCommand request, CancellationToken cancellationToken)
    {
        var access = await contentAccess.ForChangeAsync(request.CourseId, cancellationToken);
        if (!access.Succeeded)
        {
            return ReorderFaqItemsResult.Failure(access.Error switch
            {
                CourseContentAccessError.Forbidden => ReorderFaqItemsError.Forbidden,
                CourseContentAccessError.CourseArchived => ReorderFaqItemsError.CourseArchived,
                _ => ReorderFaqItemsError.NotFound
            });
        }

        var items = await faq.ListAsync(request.CourseId, cancellationToken);
        var byId = items.ToDictionary(item => item.Id);

        var sameSet = request.ItemIds.Count == items.Count
            && request.ItemIds.Distinct().Count() == items.Count
            && request.ItemIds.All(byId.ContainsKey);
        if (!sameSet)
        {
            return ReorderFaqItemsResult.Failure(ReorderFaqItemsError.OrderMismatch);
        }

        var now = timeProvider.GetUtcNow();
        for (var index = 0; index < request.ItemIds.Count; index++)
        {
            var item = byId[request.ItemIds[index]];
            if (item.SortOrder != index)
            {
                item.MoveTo(index, now);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ReorderFaqItemsResult.Success();
    }
}
