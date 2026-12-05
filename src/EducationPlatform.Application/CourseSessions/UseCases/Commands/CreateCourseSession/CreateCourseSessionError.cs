namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CreateCourseSession;

public enum CreateCourseSessionError
{
    Forbidden,
    CourseNotFound,
    CourseArchived,
    ScheduleOverlap
}
