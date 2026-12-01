using FluentValidation;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;

public sealed class GetCoursesQueryValidator
    : AbstractValidator<GetCoursesQuery>
{
    public GetCoursesQueryValidator()
    {
        RuleFor(query => query.PageNumber)
            .GreaterThan(0);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, 100);
    }
}
