namespace EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;

public enum ArchiveCourseError
{
    Forbidden,
    NotFound,
    InvalidStatus,
    SessionLive,
    ConcurrentChange
}
