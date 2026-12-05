namespace EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;

public enum EnrollStudentError
{
    Forbidden,
    CourseNotFound,
    CourseNotAvailable,
    AlreadyEnrolled,
    RemovedByStaff
}
