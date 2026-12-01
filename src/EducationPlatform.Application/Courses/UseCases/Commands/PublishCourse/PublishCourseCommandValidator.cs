using FluentValidation;

namespace EducationPlatform.Application.Courses.UseCases.Commands.PublishCourse;

public sealed class PublishCourseCommandValidator
    : AbstractValidator<PublishCourseCommand>
{
    public PublishCourseCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty();
    }
}
