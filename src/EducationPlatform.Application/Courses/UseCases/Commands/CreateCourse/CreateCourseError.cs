namespace EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;

public enum CreateCourseError
{
    Forbidden,
    TeacherRequired,
    TeacherAssignmentNotAllowed,
    InvalidTeacher
}
