using FluentValidation;

namespace EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;

public sealed class UpdateCourseDetailsCommandValidator
    : AbstractValidator<UpdateCourseDetailsCommand>
{
    public UpdateCourseDetailsCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty();

        RuleFor(command => command.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(command => command.Description)
            .MaximumLength(4000);
    }
}
