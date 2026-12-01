using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;

public sealed record ArchiveCourseResult(
    Course? Course,
    ArchiveCourseError? Error)
{
    public bool Succeeded => Course is not null;

    public static ArchiveCourseResult Success(Course course) =>
        new(course, null);

    public static ArchiveCourseResult Failure(ArchiveCourseError error) =>
        new(null, error);
}
