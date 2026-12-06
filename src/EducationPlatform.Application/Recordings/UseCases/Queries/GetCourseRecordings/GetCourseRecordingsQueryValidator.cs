using FluentValidation;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetCourseRecordings;

public sealed class GetCourseRecordingsQueryValidator : AbstractValidator<GetCourseRecordingsQuery>
{
    public GetCourseRecordingsQueryValidator()
    {
        RuleFor(query => query.CourseId).NotEmpty();
    }
}
