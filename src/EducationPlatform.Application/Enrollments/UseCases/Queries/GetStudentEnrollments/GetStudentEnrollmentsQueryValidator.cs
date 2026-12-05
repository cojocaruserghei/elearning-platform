using FluentValidation;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetStudentEnrollments;

public sealed class GetStudentEnrollmentsQueryValidator
    : AbstractValidator<GetStudentEnrollmentsQuery>
{
    public GetStudentEnrollmentsQueryValidator()
    {
        RuleFor(query => query.StudentId)
            .NotEmpty();

        RuleFor(query => query.PageNumber)
            .GreaterThan(0);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, 100);
    }
}
