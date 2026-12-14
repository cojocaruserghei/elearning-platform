using FluentValidation;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.ResolveQuestion;

public sealed class ResolveQuestionCommandValidator : AbstractValidator<ResolveQuestionCommand>
{
    public ResolveQuestionCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.QuestionId).NotEmpty();
        RuleFor(x => x.LastMessageId).NotEmpty();
    }
}
