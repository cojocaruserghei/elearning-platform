using FluentValidation;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyCourseEnrollment;

public sealed class GetMyCourseEnrollmentQueryValidator
    : AbstractValidator<GetMyCourseEnrollmentQuery>
{
    public GetMyCourseEnrollmentQueryValidator()
    {
        RuleFor(query => query.CourseId)
            .NotEmpty();
    }
}
