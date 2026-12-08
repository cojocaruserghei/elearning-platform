using FluentValidation;

namespace EducationPlatform.Application.Courses.Covers.UseCases.Commands.RemoveCourseCover;

public sealed class RemoveCourseCoverCommandValidator : AbstractValidator<RemoveCourseCoverCommand>
{
    public RemoveCourseCoverCommandValidator()
    {
        RuleFor(command => command.CourseId).NotEmpty();
    }
}
