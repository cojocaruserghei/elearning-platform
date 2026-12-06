namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.UpdateFaqItem;

public sealed record UpdateFaqItemResult(bool Succeeded, UpdateFaqItemError? Error)
{
    public static UpdateFaqItemResult Success() => new(true, null);

    public static UpdateFaqItemResult Failure(UpdateFaqItemError error) => new(false, error);
}
