using FluentValidation;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.UpdateCourseSessionDetails;

public sealed class UpdateCourseSessionDetailsCommandValidator
    : AbstractValidator<UpdateCourseSessionDetailsCommand>
{
    public UpdateCourseSessionDetailsCommandValidator()
    {
        RuleFor(x => x.CourseId)
            .NotEmpty();

        RuleFor(x => x.SessionId)
            .NotEmpty();

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .MaximumLength(4000);
    }
}
