using FluentValidation;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;

public sealed class GetCoursesQueryValidator
    : AbstractValidator<GetCoursesQuery>
{
    public const int MaxSearchLength = 200;

    public GetCoursesQueryValidator()
    {
        RuleFor(query => query.PageNumber)
            .GreaterThan(0);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, 100);

        // 016 data-model.md CourseListFilter.Search: at most 200 characters after trimming.
        RuleFor(query => query.Search)
            .Must(search => search is null || search.Trim().Length <= MaxSearchLength)
            .WithMessage($"Search must be {MaxSearchLength} characters or fewer.");

        RuleFor(query => query.Status)
            .IsInEnum()
            .When(query => query.Status.HasValue);

        RuleFor(query => query.TeacherId)
            .NotEqual(Guid.Empty)
            .When(query => query.TeacherId.HasValue)
            .WithMessage("Teacher ID must not be empty.");

        RuleFor(query => query.Sort)
            .IsInEnum();
    }
}
