using FluentValidation;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;

public sealed class EnrollStudentCommandValidator
    : AbstractValidator<EnrollStudentCommand>
{
    public EnrollStudentCommandValidator()
    {
        RuleFor(command => command.CourseId)
            .NotEmpty();
    }
}
