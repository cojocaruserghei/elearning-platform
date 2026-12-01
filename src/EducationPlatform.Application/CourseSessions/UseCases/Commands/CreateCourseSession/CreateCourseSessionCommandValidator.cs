using FluentValidation;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CreateCourseSession;

public sealed class CreateCourseSessionCommandValidator
    : AbstractValidator<CreateCourseSessionCommand>
{
    public CreateCourseSessionCommandValidator()
    {
        RuleFor(x => x.CourseId)
            .NotEmpty();

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .MaximumLength(4000);

        RuleFor(x => x.EndsAt)
            .GreaterThan(x => x.StartsAt)
            .WithMessage("The session end time must be later than its start time.");
    }
}
