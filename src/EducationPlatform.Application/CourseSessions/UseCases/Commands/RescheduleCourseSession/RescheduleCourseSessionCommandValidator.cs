using FluentValidation;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;

public sealed class RescheduleCourseSessionCommandValidator
    : AbstractValidator<RescheduleCourseSessionCommand>
{
    public RescheduleCourseSessionCommandValidator()
    {
        RuleFor(x => x.CourseId)
            .NotEmpty();

        RuleFor(x => x.SessionId)
            .NotEmpty();

        RuleFor(x => x.EndsAt)
            .GreaterThan(x => x.StartsAt)
            .WithMessage("The session end time must be later than its start time.");
    }
}
