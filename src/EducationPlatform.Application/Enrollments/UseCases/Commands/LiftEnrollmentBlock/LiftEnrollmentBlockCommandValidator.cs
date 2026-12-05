using FluentValidation;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.LiftEnrollmentBlock;

public sealed class LiftEnrollmentBlockCommandValidator
    : AbstractValidator<LiftEnrollmentBlockCommand>
{
    public LiftEnrollmentBlockCommandValidator()
    {
        RuleFor(command => command.CourseId)
            .NotEmpty();

        RuleFor(command => command.StudentId)
            .NotEmpty();
    }
}
