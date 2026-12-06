using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Faq;

/// <summary>A course with FAQ entries kept in a list behind the repository mock.</summary>
internal sealed class FaqTestKit
{
    public FaqTestKit(ContentTestKit content)
    {
        Content = content;
        Faq.Setup(x => x.ListAsync(content.Course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => Items.OrderBy(i => i.SortOrder).ToList());
        Faq.Setup(x => x.CountAsync(content.Course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => Items.Count);
        Faq.Setup(x => x.GetMaxSortOrderAsync(content.Course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => Items.Count == 0 ? -1 : Items.Max(i => i.SortOrder));
        Faq.Setup(x => x.GetByIdAsync(content.Course.Id, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, Guid id, CancellationToken _) => Items.SingleOrDefault(i => i.Id == id));
    }

    public ContentTestKit Content { get; }

    public List<CourseFaqItem> Items { get; } = [];

    public Mock<ICourseFaqRepository> Faq { get; } = new();

    public Mock<ICourseContentNotifier> Notifier { get; } = new();

    public CourseFaqItem Add(int sortOrder, string question = "Q?")
    {
        var item = CourseFaqItem.Create(
            Guid.NewGuid(),
            Content.Course.Id,
            question,
            "A.",
            sortOrder,
            ContentTestKit.Now.AddDays(-1));
        Items.Add(item);
        return item;
    }

    public void VerifyNotNotified() => Notifier.VerifyNoOtherCalls();
}
