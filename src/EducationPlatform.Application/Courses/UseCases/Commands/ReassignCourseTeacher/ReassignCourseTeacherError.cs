namespace EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;

public enum ReassignCourseTeacherError
{
    Forbidden,
    NotFound,
    Archived,
    InvalidTeacher,

    /// <summary>027 FR-013: a session of the course is Live.</summary>
    SessionLive,

    /// <summary>027 research R2: the selected teacher already teaches the course.</summary>
    SameTeacher
}
