namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.DeleteFaqItem;

public sealed record DeleteFaqItemResult(bool Succeeded, DeleteFaqItemError? Error)
{
    public static DeleteFaqItemResult Success() => new(true, null);

    public static DeleteFaqItemResult Failure(DeleteFaqItemError error) => new(false, error);
}
