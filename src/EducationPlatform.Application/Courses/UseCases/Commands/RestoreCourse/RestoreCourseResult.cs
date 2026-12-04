using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.UseCases.Commands.RestoreCourse;

public sealed record RestoreCourseResult(
    Course? Course,
    RestoreCourseError? Error)
{
    public bool Succeeded => Course is not null;

    public static RestoreCourseResult Success(Course course) =>
        new(course, null);

    public static RestoreCourseResult Failure(RestoreCourseError error) =>
        new(null, error);
}
