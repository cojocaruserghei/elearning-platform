using FluentValidation;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetCourseRoster;

public sealed class GetCourseRosterQueryValidator
    : AbstractValidator<GetCourseRosterQuery>
{
    public GetCourseRosterQueryValidator()
    {
        RuleFor(query => query.CourseId)
            .NotEmpty();

        RuleFor(query => query.PageNumber)
            .GreaterThan(0);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, 100);
    }
}
