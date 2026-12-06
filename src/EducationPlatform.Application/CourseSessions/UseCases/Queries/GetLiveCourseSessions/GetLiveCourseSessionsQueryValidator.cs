using FluentValidation;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetLiveCourseSessions;

public sealed class GetLiveCourseSessionsQueryValidator
    : AbstractValidator<GetLiveCourseSessionsQuery>
{
    public GetLiveCourseSessionsQueryValidator()
    {
        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, GetLiveCourseSessionsQuery.MaxPageSize);
    }
}
