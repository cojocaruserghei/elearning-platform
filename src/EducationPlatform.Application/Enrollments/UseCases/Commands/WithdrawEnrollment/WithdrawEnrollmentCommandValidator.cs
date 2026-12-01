using FluentValidation;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.WithdrawEnrollment;

public sealed class WithdrawEnrollmentCommandValidator
    : AbstractValidator<WithdrawEnrollmentCommand>
{
    public WithdrawEnrollmentCommandValidator()
    {
        RuleFor(command => command.CourseId)
            .NotEmpty();
    }
}
