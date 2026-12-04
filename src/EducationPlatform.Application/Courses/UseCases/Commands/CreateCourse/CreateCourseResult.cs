using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;

public sealed record CreateCourseResult(
    Course? Course,
    CreateCourseError? Error)
{
    public bool Succeeded => Course is not null;

    public static CreateCourseResult Success(Course course) =>
        new(course, null);

    public static CreateCourseResult Failure(CreateCourseError error) =>
        new(null, error);
}
