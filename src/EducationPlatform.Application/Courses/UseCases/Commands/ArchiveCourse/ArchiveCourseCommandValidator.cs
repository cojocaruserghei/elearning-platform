using FluentValidation;

namespace EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;

public sealed class ArchiveCourseCommandValidator
    : AbstractValidator<ArchiveCourseCommand>
{
    public ArchiveCourseCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty();
    }
}
