using EducationPlatform.Domain.Entities;
using FluentValidation;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendFollowUp;

public sealed class SendFollowUpCommandValidator : AbstractValidator<SendFollowUpCommand>
{
    public SendFollowUpCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.QuestionId).NotEmpty();
        this.AddTextRules(x => x.Text, CourseQuestion.MaxStudentMessageLength);
    }
}
