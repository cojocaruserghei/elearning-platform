using EducationPlatform.Domain.Entities;
using FluentValidation;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.CorrectReply;

public sealed class CorrectReplyCommandValidator : AbstractValidator<CorrectReplyCommand>
{
    public CorrectReplyCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.QuestionId).NotEmpty();
        RuleFor(x => x.MessageId).NotEmpty();
        this.AddTextRules(x => x.Text, CourseQuestion.MaxReplyLength);
    }
}
