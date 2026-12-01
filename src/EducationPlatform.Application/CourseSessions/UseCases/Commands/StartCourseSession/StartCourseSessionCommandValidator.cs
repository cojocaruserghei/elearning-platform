using FluentValidation;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;

public sealed class StartCourseSessionCommandValidator
    : AbstractValidator<StartCourseSessionCommand>
{
    public StartCourseSessionCommandValidator()
    {
        RuleFor(x => x.CourseId)
            .NotEmpty();

        RuleFor(x => x.SessionId)
            .NotEmpty();
    }
}
