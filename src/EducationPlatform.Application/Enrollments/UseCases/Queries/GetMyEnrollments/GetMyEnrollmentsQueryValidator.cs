using FluentValidation;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyEnrollments;

public sealed class GetMyEnrollmentsQueryValidator
    : AbstractValidator<GetMyEnrollmentsQuery>
{
    public GetMyEnrollmentsQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);
    }
}
