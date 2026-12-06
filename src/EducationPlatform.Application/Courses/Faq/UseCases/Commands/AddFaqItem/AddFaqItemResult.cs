using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.AddFaqItem;

public sealed record AddFaqItemResult(bool Succeeded, AddFaqItemError? Error, CourseFaqItem? Item)
{
    public static AddFaqItemResult Success(CourseFaqItem item) => new(true, null, item);

    public static AddFaqItemResult Failure(AddFaqItemError error) => new(false, error, null);
}
