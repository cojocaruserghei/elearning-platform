using FluentValidation;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherClashes;

public sealed class GetCourseTeacherClashesQueryValidator : AbstractValidator<GetCourseTeacherClashesQuery>
{
    public GetCourseTeacherClashesQueryValidator()
    {
        RuleFor(query => query.CourseId).NotEmpty();
        RuleFor(query => query.TeacherId).NotEmpty();
    }
}
