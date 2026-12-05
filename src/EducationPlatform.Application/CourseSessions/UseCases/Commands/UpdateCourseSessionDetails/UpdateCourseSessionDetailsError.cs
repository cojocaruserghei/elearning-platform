namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.UpdateCourseSessionDetails;

public enum UpdateCourseSessionDetailsError
{
    Forbidden,
    CourseNotFound,
    SessionNotFound,
    SessionDoesNotBelongToCourse,
    SessionCannotBeUpdated,
    CourseArchived,
    ConcurrentChange
}
