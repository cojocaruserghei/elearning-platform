using FluentValidation;

namespace EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;

public sealed class ReassignCourseTeacherCommandValidator
    : AbstractValidator<ReassignCourseTeacherCommand>
{
    public ReassignCourseTeacherCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty();

        RuleFor(command => command.TeacherId)
            .NotEmpty();
    }
}
