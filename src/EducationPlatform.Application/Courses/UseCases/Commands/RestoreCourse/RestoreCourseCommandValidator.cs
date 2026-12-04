using FluentValidation;

namespace EducationPlatform.Application.Courses.UseCases.Commands.RestoreCourse;

public sealed class RestoreCourseCommandValidator
    : AbstractValidator<RestoreCourseCommand>
{
    public RestoreCourseCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty();
    }
}
