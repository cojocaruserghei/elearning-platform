using FluentValidation;

namespace EducationPlatform.Application.Courses.Questions;

/// <summary>The length of a question or a reply after trimming (029 FR-002, FR-008). The messages never quote it.</summary>
internal static class QuestionTextRules
{
    public static void AddTextRules<T>(this AbstractValidator<T> validator, Func<T, string?> text, int maxLength)
    {
        validator.RuleFor(x => text(x))
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("The text is required.")
            .Must(value => value is null || value.Trim().Length <= maxLength)
            .WithMessage($"The text must be at most {maxLength} characters.")
            .OverridePropertyName("Text");
    }
}
