using FluentValidation;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CreateCourseSession;

public sealed class CreateCourseSessionCommandValidator
    : AbstractValidator<CreateCourseSessionCommand>
{
    public CreateCourseSessionCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.CourseId)
            .NotEmpty();

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .MaximumLength(4000);

        // 003 FR-003a.
        RuleFor(x => x.StartsAt)
            .Must(startsAt => startsAt >= timeProvider.GetUtcNow())
            .WithMessage("The session cannot start in the past.");

        RuleFor(x => x.EndsAt)
            .GreaterThan(x => x.StartsAt)
            .WithMessage("The session end time must be later than its start time.");
    }
}
