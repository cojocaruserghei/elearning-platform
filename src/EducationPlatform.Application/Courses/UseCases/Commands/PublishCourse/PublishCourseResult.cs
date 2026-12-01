using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.UseCases.Commands.PublishCourse;

public sealed record PublishCourseResult(
    Course? Course,
    PublishCourseError? Error)
{
    public bool Succeeded => Course is not null;

    public static PublishCourseResult Success(Course course) =>
        new(course, null);

    public static PublishCourseResult Failure(PublishCourseError error) =>
        new(null, error);
}
