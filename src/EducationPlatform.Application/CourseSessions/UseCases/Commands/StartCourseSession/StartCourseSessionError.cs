namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;

public enum StartCourseSessionError
{
    Forbidden,
    CourseNotFound,
    SessionNotFound,
    SessionDoesNotBelongToCourse,
    SessionCannotBeStarted,
    CourseArchived,
    ConcurrentChange,
    OutsideStartWindow
}
