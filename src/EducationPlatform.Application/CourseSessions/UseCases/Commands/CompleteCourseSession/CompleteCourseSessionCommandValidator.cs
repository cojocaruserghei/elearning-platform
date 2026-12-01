using FluentValidation;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CompleteCourseSession;

public sealed class CompleteCourseSessionCommandValidator
    : AbstractValidator<CompleteCourseSessionCommand>
{
    public CompleteCourseSessionCommandValidator()
    {
        RuleFor(x => x.CourseId)
            .NotEmpty();

        RuleFor(x => x.SessionId)
            .NotEmpty();
    }
}
