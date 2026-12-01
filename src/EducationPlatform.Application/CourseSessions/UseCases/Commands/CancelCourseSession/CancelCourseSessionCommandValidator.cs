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
    }
}
