namespace EducationPlatform.Application.Courses.UseCases.Commands.DeleteCourse;

public enum DeleteCourseError
{
    Forbidden,
    NotFound,
    InvalidStatus,
    HasContent
}
