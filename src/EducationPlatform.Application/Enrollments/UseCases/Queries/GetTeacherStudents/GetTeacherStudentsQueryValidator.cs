using FluentValidation;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetTeacherStudents;

/// <summary>data-model.md <c>TeacherStudentFilter</c>: Search, Status, Page and PageSize.</summary>
public sealed class GetTeacherStudentsQueryValidator
    : AbstractValidator<GetTeacherStudentsQuery>
{
    public const int MaxSearchLength = 100;
    public const int MaxPageSize = 50;

    public GetTeacherStudentsQueryValidator()
    {
        RuleFor(query => query.Search)
            .Must(search => search is null || search.Trim().Length <= MaxSearchLength)
            .WithMessage($"Search must be at most {MaxSearchLength} characters.");

        RuleFor(query => query.Status)
            .IsInEnum();

        RuleFor(query => query.Page)
            .GreaterThan(0);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, MaxPageSize);
    }
}
