using FluentValidation;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;

public sealed class EnrollStudentCommandValidator
    : AbstractValidator<EnrollStudentCommand>
{
    public EnrollStudentCommandValidator()
    {
        RuleFor(command => command.CourseId)
            .NotEmpty();

        // A malformed token isn't a validation error: it is answered as "not valid" (008 research R2).
        RuleFor(command => command.InvitationToken)
            .MaximumLength(256);
    }
}
