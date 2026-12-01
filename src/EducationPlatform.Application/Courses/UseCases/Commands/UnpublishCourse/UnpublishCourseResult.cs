using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.UseCases.Commands.UnpublishCourse;

public sealed record UnpublishCourseResult(
    Course? Course,
    UnpublishCourseError? Error)
{
    public bool Succeeded => Course is not null;
    public static UnpublishCourseResult Success(Course course) =>
        new(course, null);
    public static UnpublishCourseResult Failure(UnpublishCourseError? error) =>
        new(null, error);
}
