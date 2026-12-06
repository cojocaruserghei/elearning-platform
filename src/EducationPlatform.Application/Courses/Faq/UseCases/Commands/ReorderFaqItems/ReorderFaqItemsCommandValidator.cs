using FluentValidation;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.ReorderFaqItems;

/// <summary>Shape only; whether the IDs are exactly the course's entries is the handler's <c>OrderMismatch</c>.</summary>
public sealed class ReorderFaqItemsCommandValidator : AbstractValidator<ReorderFaqItemsCommand>
{
    public ReorderFaqItemsCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.ItemIds).NotNull();
        RuleForEach(x => x.ItemIds).NotEmpty();
    }
}
