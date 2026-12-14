using EducationPlatform.Domain.Entities;
using FluentValidation;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;

public sealed class SendReplyCommandValidator : AbstractValidator<SendReplyCommand>
{
    public SendReplyCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.QuestionId).NotEmpty();
        this.AddTextRules(x => x.Text, CourseQuestion.MaxReplyLength);
    }
}
