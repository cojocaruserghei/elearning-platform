namespace EducationPlatform.Application.Enrollments.UseCases.Commands.RemoveStudentFromCourse;

public enum RemoveStudentFromCourseError
{
    Forbidden,
    CourseNotFound,
    EnrollmentNotFound,
    CourseArchived,
    AlreadyWithdrawn
}
