using FluentValidation;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetCourseQuestions;

public sealed class GetCourseQuestionsQueryValidator : AbstractValidator<GetCourseQuestionsQuery>
{
    public const int MaxPageSize = 50;

    public GetCourseQuestionsQueryValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.PageNumber).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize);
    }
}
