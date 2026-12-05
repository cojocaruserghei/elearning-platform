using FluentValidation;

namespace EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourses;

/// <summary>Paging as in 001: page at least 1, size 1 to 100 (006 User Story 1, scenario 4).</summary>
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
    }
}
