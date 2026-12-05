using EducationPlatform.Domain.Entities;
using FluentValidation;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;

public sealed class RescheduleCourseSessionCommandValidator
    : AbstractValidator<RescheduleCourseSessionCommand>
{
    public RescheduleCourseSessionCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.CourseId)
            .NotEmpty();

        RuleFor(x => x.SessionId)
            .NotEmpty();

        // 003 FR-003a.
        RuleFor(x => x.StartsAt)
            .Must(startsAt => startsAt >= timeProvider.GetUtcNow())
            .WithMessage("The session cannot start in the past.");

        RuleFor(x => x.EndsAt)
            .GreaterThan(x => x.StartsAt)
            .WithMessage("The session end time must be later than its start time.");

        // 003 FR-014.
        RuleFor(x => x.Reason)
            .NotEmpty()
            .MaximumLength(CourseSession.MaxChangeReasonLength);
    }
}
