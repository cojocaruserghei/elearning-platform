using FluentValidation;

namespace EducationPlatform.Application.Courses.UseCases.Commands.DeleteCourse;

public sealed class DeleteCourseCommandValidator
    : AbstractValidator<DeleteCourseCommand>
{
    public DeleteCourseCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty();
    }
}
