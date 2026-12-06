namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.ReorderFaqItems;

public sealed record ReorderFaqItemsResult(bool Succeeded, ReorderFaqItemsError? Error)
{
    public static ReorderFaqItemsResult Success() => new(true, null);

    public static ReorderFaqItemsResult Failure(ReorderFaqItemsError error) => new(false, error);
}
