using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;

public sealed record UpdateCourseDetailsResult(
    Course? Course,
    UpdateCourseDetailsError? Error)
{
    public bool Succeeded => Course is not null;

    public static UpdateCourseDetailsResult Success(Course course) =>
        new(course, null);

    public static UpdateCourseDetailsResult Failure(
        UpdateCourseDetailsError error) =>
        new(null, error);
}
