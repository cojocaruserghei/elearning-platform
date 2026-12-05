namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CompleteCourseSession;

public enum CompleteCourseSessionError
{
    Forbidden,
    CourseNotFound,
    SessionNotFound,
    SessionDoesNotBelongToCourse,
    SessionCannotBeCompleted,
    CourseArchived,
    ConcurrentChange
}
