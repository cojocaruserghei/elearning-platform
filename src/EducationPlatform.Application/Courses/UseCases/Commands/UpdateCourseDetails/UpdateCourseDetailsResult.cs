using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;

public sealed record UpdateCourseDetailsResult(
    Course? Course,
    string? Error)
{
    public bool Succeeded => Course is not null;

    public static UpdateCourseDetailsResult Success(Course course) =>
        new(course, null);

    public static UpdateCourseDetailsResult Failure(string error) =>
        new(null, error);
}
