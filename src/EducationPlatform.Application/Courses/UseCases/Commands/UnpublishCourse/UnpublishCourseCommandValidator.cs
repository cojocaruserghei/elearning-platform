using FluentValidation;

namespace EducationPlatform.Application.Courses.UseCases.Commands.UnpublishCourse;

public sealed class UnpublishCourseCommandValidator
    : AbstractValidator<UnpublishCourseCommand>
{
    public UnpublishCourseCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty();
    }
}
