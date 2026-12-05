using FluentValidation;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.RemoveStudentFromCourse;

public sealed class RemoveStudentFromCourseCommandValidator
    : AbstractValidator<RemoveStudentFromCourseCommand>
{
    public RemoveStudentFromCourseCommandValidator()
    {
        RuleFor(command => command.CourseId)
            .NotEmpty();

        RuleFor(command => command.StudentId)
            .NotEmpty();
    }
}
