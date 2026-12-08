using EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;
using FluentValidation;

namespace EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourses;

/// <summary>
/// Paging as in 001: page at least 1, size 1 to 100 (006 User Story 1, scenario 4). 020: the search has the
/// Courses list's limit, and the order must be a known one.
/// </summary>
public sealed class GetCatalogCoursesQueryValidator
    : AbstractValidator<GetCatalogCoursesQuery>
{
    public const int MaxPageSize = 100;

    public GetCatalogCoursesQueryValidator()
    {
        RuleFor(query => query.PageNumber)
            .GreaterThan(0);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, MaxPageSize);

        RuleFor(query => query.Search)
            .Must(search => search is null || search.Trim().Length <= GetCoursesQueryValidator.MaxSearchLength)
            .WithMessage($"Search must be {GetCoursesQueryValidator.MaxSearchLength} characters or fewer.");

        RuleFor(query => query.Sort)
            .IsInEnum();
    }
}
