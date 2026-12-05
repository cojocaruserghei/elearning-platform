using EducationPlatform.Domain.Entities;
using FluentValidation;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;

public sealed class CancelCourseSessionCommandValidator
    : AbstractValidator<CancelCourseSessionCommand>
{
    public CancelCourseSessionCommandValidator()
    {
        RuleFor(x => x.CourseId)
            .NotEmpty();

        RuleFor(x => x.SessionId)
            .NotEmpty();

        // 003 FR-014.
        RuleFor(x => x.Reason)
            .NotEmpty()
            .MaximumLength(CourseSession.MaxChangeReasonLength);
    }
}
