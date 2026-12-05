namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;

public enum RescheduleCourseSessionError
{
    Forbidden,
    CourseNotFound,
    SessionNotFound,
    SessionDoesNotBelongToCourse,
    SessionCannotBeRescheduled,
    CourseArchived,
    ConcurrentChange,
    ScheduleOverlap
}
