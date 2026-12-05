namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;

public enum CancelCourseSessionError
{
    Forbidden,
    CourseNotFound,
    SessionNotFound,
    SessionDoesNotBelongToCourse,
    SessionCannotBeCancelled,
    CourseArchived,
    ConcurrentChange
}
